package economy_service.service;

import commonlib.contracts.ItemQuantity;
import commonlib.contracts.KafkaTopics;
import commonlib.contracts.TradeCompletedEvent;
import economy_service.dto.*;
import economy_service.entity.*;
import economy_service.entity.enums.*;
import commonlib.exception.BusinessException;
import commonlib.exception.CommonErrorCode;
import economy_service.mapper.EconomyMapper;
import economy_service.outbox.EconomyOutboxService;
import economy_service.repository.*;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.springframework.data.domain.Page;
import org.springframework.data.domain.PageRequest;
import org.springframework.data.domain.Pageable;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Instant;
import java.time.temporal.ChronoUnit;
import java.util.*;

@Service
@RequiredArgsConstructor
@Slf4j
public class MarketServiceImpl implements MarketService {

    private final MarketListingRepository listingRepository;
    private final MarketOrderRepository orderRepository;
    private final MarketTickerRepository tickerRepository;
    private final PriceCandleRepository candleRepository;
    private final WalletRepository walletRepository;
    private final WalletTransactionRepository walletTransactionRepository;
    private final ItemCatalogRepository itemCatalogRepository;
    private final EscrowRecordRepository escrowRepository;
    private final EconomyInventoryService inventoryService;
    private final EconomyOutboxService outboxService;
    private final EconomyMapper mapper;

    @Override
    @Transactional(readOnly = true)
    public Page<MarketListingResponse> getActiveListings(String itemCode, Pageable pageable) {
        if (itemCode != null && !itemCode.isBlank()) {
            return listingRepository.findByItemCodeAndStatusOrderByUnitPriceAsc(itemCode, ListingStatus.ACTIVE, pageable)
                    .map(mapper::toListingResponse);
        }
        return listingRepository.findByStatusOrderByCreatedAtDesc(ListingStatus.ACTIVE, pageable)
                .map(mapper::toListingResponse);
    }

    @Override
    @Transactional
    public MarketListingResponse createListing(UUID sellerId, MarketListingRequest request) {
        // Reserve items from seller's inventory into escrow
        UUID reservationId = UUID.randomUUID();
        ReserveOutcome outcome = inventoryService.reserveItems(
                sellerId,
                List.of(new ItemQuantity(request.itemCode(), request.quantity())),
                reservationId,
                ReservationReason.TRADE_OFFER
        );

        if (!outcome.success()) {
            throw new BusinessException(CommonErrorCode.INSUFFICIENT_ITEMS, "Not enough items in inventory to list on market: " + outcome.failureReason());
        }

        Instant now = Instant.now();
        Instant expiresAt = now.plus(48, ChronoUnit.HOURS);

        MarketListing listing = MarketListing.builder()
                .sellerId(sellerId)
                .itemCode(request.itemCode())
                .quality(100)
                .initialQuantity(request.quantity())
                .remainingQuantity(request.quantity())
                .unitPrice(request.unitPrice())
                .status(ListingStatus.ACTIVE)
                .version(0L)
                .expiresAt(expiresAt)
                .createdAt(now)
                .updatedAt(now)
                .build();

        MarketListing saved = listingRepository.save(listing);

        // Record escrow
        EscrowRecord escrow = EscrowRecord.builder()
                .playerId(sellerId)
                .itemCode(request.itemCode())
                .quantity(request.quantity())
                .slots(Map.of("reservationId", reservationId.toString()))
                .reason(EscrowReason.MARKET_LISTING)
                .refId(saved.getListingId())
                .createdAt(now)
                .build();
        escrowRepository.save(escrow);

        log.info("Player {} created market listing {} for {} x {} at {} gold/ea",
                sellerId, saved.getListingId(), request.quantity(), request.itemCode(), request.unitPrice());
        return mapper.toListingResponse(saved);
    }

    @Override
    @Transactional
    public MarketOrderResponse buyListing(UUID buyerId, UUID listingId, BuyOrderRequest request) {
        MarketListing listing = listingRepository.findById(listingId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "Listing not found: " + listingId));

        if (listing.getStatus() != ListingStatus.ACTIVE) {
            throw new BusinessException(CommonErrorCode.BAD_REQUEST, "Listing is not active: " + listing.getStatus());
        }
        if (listing.getSellerId().equals(buyerId)) {
            throw new BusinessException(CommonErrorCode.BAD_REQUEST, "Cannot purchase your own listing");
        }
        if (listing.getRemainingQuantity() < request.quantity()) {
            throw new BusinessException(CommonErrorCode.BAD_REQUEST, "Requested quantity (" + request.quantity() + ") exceeds remaining quantity (" + listing.getRemainingQuantity() + ")");
        }

        long totalPrice = (long) request.quantity() * listing.getUnitPrice();
        long tax = (long) Math.floor(totalPrice * 0.05); // 5% marketplace transaction tax
        long sellerEarnings = totalPrice - tax;

        // Buyer wallet check & debit
        Wallet buyerWallet = walletRepository.findByPlayerId(buyerId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "Buyer wallet not found: " + buyerId));

        if (buyerWallet.getCoins() < totalPrice) {
            throw new BusinessException(CommonErrorCode.INSUFFICIENT_FUNDS, "Insufficient coins. Required: " + totalPrice + ", Available: " + buyerWallet.getCoins());
        }

        buyerWallet.setCoins(buyerWallet.getCoins() - totalPrice);
        walletRepository.save(buyerWallet);

        // Seller wallet credit
        Wallet sellerWallet = walletRepository.findByPlayerId(listing.getSellerId())
                .orElseThrow(() -> new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "Seller wallet not found: " + listing.getSellerId()));
        sellerWallet.setCoins(sellerWallet.getCoins() + sellerEarnings);
        walletRepository.save(sellerWallet);

        // Deliver item to buyer's inventory (or mailbox if full)
        inventoryService.addItem(buyerId, listing.getItemCode(), request.quantity(), listing.getQuality(), MailboxSourceType.HARVEST_OVERFLOW, listing.getListingId());

        // Update listing remaining quantity
        int remaining = listing.getRemainingQuantity() - request.quantity();
        listing.setRemainingQuantity(remaining);
        if (remaining == 0) {
            listing.setStatus(ListingStatus.SOLD);
        }
        listingRepository.save(listing);

        Instant now = Instant.now();
        MarketOrder order = MarketOrder.builder()
                .listingId(listingId)
                .buyerId(buyerId)
                .quantity(request.quantity())
                .unitPrice(listing.getUnitPrice())
                .totalPrice(totalPrice)
                .tax(tax)
                .status(OrderStatus.COMPLETED)
                .createdAt(now)
                .build();
        MarketOrder savedOrder = orderRepository.save(order);

        // Publish TradeCompletedEvent
        UUID eventId = UUID.randomUUID();
        TradeCompletedEvent tradeEvent = new TradeCompletedEvent(
                eventId,
                listingId,
                savedOrder.getOrderId(),
                listing.getSellerId(),
                buyerId,
                listing.getItemCode(),
                request.quantity(),
                listing.getUnitPrice(),
                totalPrice,
                tax,
                now
        );
        outboxService.enqueue(KafkaTopics.TRADE_COMPLETED, "TRADE", savedOrder.getOrderId().toString(), tradeEvent);

        log.info("Player {} bought {} x {} from listing {} for total {} coins (tax: {})",
                buyerId, request.quantity(), listing.getItemCode(), listingId, totalPrice, tax);
        return mapper.toOrderResponse(savedOrder);
    }

    @Override
    @Transactional
    public void cancelListing(UUID sellerId, UUID listingId) {
        MarketListing listing = listingRepository.findById(listingId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "Listing not found: " + listingId));

        if (!listing.getSellerId().equals(sellerId)) {
            throw new BusinessException(CommonErrorCode.FORBIDDEN, "Not the owner of this listing");
        }
        if (listing.getStatus() != ListingStatus.ACTIVE) {
            throw new BusinessException(CommonErrorCode.BAD_REQUEST, "Listing cannot be cancelled because status is: " + listing.getStatus());
        }

        // Return remaining items to inventory or mailbox
        if (listing.getRemainingQuantity() > 0) {
            inventoryService.addItem(sellerId, listing.getItemCode(), listing.getRemainingQuantity(), listing.getQuality(), MailboxSourceType.MARKET_EXPIRED, listingId);
        }

        listing.setStatus(ListingStatus.CANCELLED);
        listingRepository.save(listing);
        log.info("Cancelled listing {} for seller {}", listingId, sellerId);
    }

    @Override
    @Transactional(readOnly = true)
    public List<MarketTickerResponse> getTickers() {
        return tickerRepository.findAll().stream()
                .map(mapper::toTickerResponse)
                .toList();
    }

    @Override
    @Transactional(readOnly = true)
    public List<PriceCandleResponse> getCandles(String itemCode, int limit) {
        return candleRepository.findByItemCodeOrderByBucketTimeDesc(itemCode, PageRequest.of(0, Math.min(limit, 100)))
                .stream()
                .map(mapper::toCandleResponse)
                .toList();
    }

    @Override
    @Transactional(readOnly = true)
    public List<NpcShopOfferResponse> getNpcOffers() {
        Map<String, MarketTicker> tickerMap = new HashMap<>();
        tickerRepository.findAll().forEach(t -> tickerMap.put(t.getItemCode(), t));

        return itemCatalogRepository.findAll().stream()
                .filter(c -> Boolean.TRUE.equals(c.getIsActive()) && Boolean.TRUE.equals(c.getIsTradable()))
                .sorted(Comparator.comparing(ItemCatalog::getCategory).thenComparing(ItemCatalog::getItemCode))
                .map(item -> {
                    MarketTicker ticker = tickerMap.get(item.getItemCode());
                    long current = ticker != null ? ticker.getCurrentPrice() : Math.max(1L, item.getBaseValue());
                    long base = ticker != null ? ticker.getBasePrice() : Math.max(1L, item.getBaseValue());
                    boolean isSeed = item.getCategory() == ItemCategory.SEED;
                    long buyPrice = isSeed ? current : Math.max(2L, Math.round(current * 1.25));
                    long sellPrice = isSeed ? Math.max(1L, current / 2) : current;
                    String trend = ticker != null && ticker.getAiState() != null
                            ? String.valueOf(ticker.getAiState().getOrDefault("trend", "STABLE"))
                            : "STABLE";
                    return new NpcShopOfferResponse(
                            item.getItemCode(),
                            item.getName(),
                            item.getCategory().name(),
                            buyPrice,
                            sellPrice,
                            base,
                            trend,
                            item.getIconAssetKey()
                    );
                })
                .toList();
    }

    @Override
    @Transactional
    public NpcTradeResponse npcBuy(UUID playerId, NpcTradeRequest request) {
        String code = request.itemCode().trim();
        ItemCatalog item = itemCatalogRepository.findById(code)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.ITEM_NOT_FOUND, "Item not found: " + code));
        if (!Boolean.TRUE.equals(item.getIsActive()) || !Boolean.TRUE.equals(item.getIsTradable())) {
            throw new BusinessException(CommonErrorCode.ITEM_NOT_TRADABLE, "Item is not tradable: " + code);
        }

        MarketTicker ticker = tickerRepository.findById(code).orElse(null);
        long tickerPrice = ticker != null ? ticker.getCurrentPrice() : Math.max(1L, item.getBaseValue());
        long unitPrice = item.getCategory() == ItemCategory.SEED ? tickerPrice : Math.max(2L, Math.round(tickerPrice * 1.25));
        long totalPrice = unitPrice * request.quantity();

        Wallet wallet = walletRepository.findByPlayerId(playerId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "Wallet not found: " + playerId));
        if (wallet.getCoins() < totalPrice) {
            throw new BusinessException(CommonErrorCode.INSUFFICIENT_FUNDS,
                    "Không đủ Coins. Cần " + totalPrice + ", hiện có " + wallet.getCoins());
        }

        long balanceAfter = wallet.getCoins() - totalPrice;
        wallet.setCoins(balanceAfter);
        walletRepository.save(wallet);

        UUID tradeRefId = UUID.randomUUID();
        walletTransactionRepository.save(WalletTransaction.builder()
                .walletId(wallet.getWalletId())
                .currency(CurrencyType.COIN)
                .amount(-totalPrice)
                .type(WalletTransactionType.SPEND)
                .balanceAfter(balanceAfter)
                .refType("NPC_BUY")
                .refId(tradeRefId)
                .build());

        inventoryService.addItem(playerId, code, request.quantity(), 100, MailboxSourceType.SYSTEM_GIFT, tradeRefId);

        if (ticker != null) {
            ticker.setDemandVolume24h(ticker.getDemandVolume24h() + request.quantity());
            tickerRepository.save(ticker);
        }

        Instant now = Instant.now();
        outboxService.enqueue(KafkaTopics.TRADE_COMPLETED, "TRADE", tradeRefId.toString(),
                new TradeCompletedEvent(UUID.randomUUID(), tradeRefId, tradeRefId, null, playerId,
                        code, request.quantity(), unitPrice, totalPrice, 0L, now));

        log.info("Player {} bought {} x {} from NPC Merchant for {} coins", playerId, request.quantity(), code, totalPrice);
        return new NpcTradeResponse("BUY", code, request.quantity(), unitPrice, totalPrice, balanceAfter);
    }

    @Override
    @Transactional
    public NpcTradeResponse npcSell(UUID playerId, NpcTradeRequest request) {
        String code = request.itemCode().trim();
        ItemCatalog item = itemCatalogRepository.findById(code)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.ITEM_NOT_FOUND, "Item not found: " + code));
        if (!Boolean.TRUE.equals(item.getIsActive()) || !Boolean.TRUE.equals(item.getIsTradable())) {
            throw new BusinessException(CommonErrorCode.ITEM_NOT_TRADABLE, "Item is not tradable: " + code);
        }

        MarketTicker ticker = tickerRepository.findById(code).orElse(null);
        long tickerPrice = ticker != null ? ticker.getCurrentPrice() : Math.max(1L, item.getBaseValue());
        long unitPrice = item.getCategory() == ItemCategory.SEED ? Math.max(1L, tickerPrice / 2) : tickerPrice;
        long totalPrice = unitPrice * request.quantity();

        UUID tradeRefId = UUID.randomUUID();
        ReserveOutcome outcome = inventoryService.reserveItems(
                playerId,
                List.of(new ItemQuantity(code, request.quantity())),
                tradeRefId,
                ReservationReason.TRADE_OFFER
        );
        if (!outcome.success()) {
            throw new BusinessException(CommonErrorCode.INSUFFICIENT_ITEMS,
                    "Không đủ vật phẩm để bán: " + code);
        }

        Wallet wallet = walletRepository.findByPlayerId(playerId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "Wallet not found: " + playerId));
        long balanceAfter = wallet.getCoins() + totalPrice;
        wallet.setCoins(balanceAfter);
        walletRepository.save(wallet);

        walletTransactionRepository.save(WalletTransaction.builder()
                .walletId(wallet.getWalletId())
                .currency(CurrencyType.COIN)
                .amount(totalPrice)
                .type(WalletTransactionType.EARN)
                .balanceAfter(balanceAfter)
                .refType("NPC_SELL")
                .refId(tradeRefId)
                .build());

        if (ticker != null) {
            ticker.setSupplyVolume24h(ticker.getSupplyVolume24h() + request.quantity());
            tickerRepository.save(ticker);
        }

        Instant now = Instant.now();
        outboxService.enqueue(KafkaTopics.TRADE_COMPLETED, "TRADE", tradeRefId.toString(),
                new TradeCompletedEvent(UUID.randomUUID(), tradeRefId, tradeRefId, playerId, null,
                        code, request.quantity(), unitPrice, totalPrice, 0L, now));

        log.info("Player {} sold {} x {} to NPC Merchant for {} coins", playerId, request.quantity(), code, totalPrice);
        return new NpcTradeResponse("SELL", code, request.quantity(), unitPrice, totalPrice, balanceAfter);
    }

    @Override
    @Transactional(readOnly = true)
    public NpcVisitorResponse getCurrentNpcVisitor(UUID playerId) {
        long nowSec = Instant.now().getEpochSecond();
        long bucket = nowSec / 1800L;
        long nextBucketSec = (bucket + 1L) * 1800L;
        long remainingSec = Math.max(1L, nextBucketSec - nowSec);
        Instant expiresAt = Instant.ofEpochSecond(nextBucketSec);

        // Alternate with randomized jitter per 30-minute bucket so Merchant & Villager NEVER appear simultaneously
        long seed = (playerId != null ? playerId.getMostSignificantBits() ^ playerId.getLeastSignificantBits() : 0L) ^ (bucket * 2654435761L);
        boolean isMerchant = ((Math.abs(seed) + bucket) % 2L) == 0L;

        if (isMerchant) {
            return new NpcVisitorResponse(
                    "MERCHANT",
                    "npc_merchant_lily",
                    "Thương Nhân Lily",
                    "Xin chào nông dân! Hôm nay tôi ghé thăm mang theo hạt giống và thu mua nông sản giá tốt đây!",
                    bucket,
                    remainingSec,
                    expiresAt
            );
        }

        return new NpcVisitorResponse(
                "VILLAGER",
                "npc_mayor_elder",
                "Trưởng Làng Elder",
                "Chào cháu! Làng đang có đơn đặt mua nông sản tươi hôm nay, cháu xem hóa đơn nhé!",
                bucket,
                remainingSec,
                expiresAt
        );
    }

    @Override
    @Transactional(readOnly = true)
    public List<VillagerOrderResponse> getVillagerOrders(UUID playerId) {
        List<ItemCatalog> candidates = itemCatalogRepository.findAll().stream()
                .filter(c -> Boolean.TRUE.equals(c.getIsActive()) && Boolean.TRUE.equals(c.getIsTradable())
                        && (c.getCategory() == ItemCategory.CROP || c.getCategory() == ItemCategory.FOOD || c.getCategory() == ItemCategory.MATERIAL))
                .sorted(Comparator.comparing(ItemCatalog::getItemCode))
                .toList();

        if (candidates.isEmpty()) return List.of();

        Map<String, MarketTicker> tickerMap = new HashMap<>();
        tickerRepository.findAll().forEach(t -> tickerMap.put(t.getItemCode(), t));

        long bucket = Instant.now().getEpochSecond() / 1800L;
        Instant expiresAt = Instant.ofEpochSecond((bucket + 1L) * 1800L);
        long seed = (playerId != null ? playerId.getMostSignificantBits() ^ playerId.getLeastSignificantBits() : 0L) ^ (bucket * 0x9E3779B97F4A7C15L);
        Random rng = new Random(seed);

        List<ItemCatalog> pool = new ArrayList<>(candidates);
        Collections.shuffle(pool, rng);

        // Random 1 to 5 distinct invoice lines per Villager visit
        int maxAllowed = Math.min(5, pool.size());
        int count = 1 + rng.nextInt(maxAllowed);

        String villagerCode = "npc_mayor_elder";
        String villagerName = "Trưởng Làng Elder";

        List<VillagerOrderResponse> orders = new ArrayList<>();
        for (int i = 0; i < count; i++) {
            ItemCatalog item = pool.get(i);
            MarketTicker ticker = tickerMap.get(item.getItemCode());
            long base = ticker != null ? ticker.getCurrentPrice() : Math.max(10L, item.getBaseValue());
            long unitPrice = Math.max(5L, Math.round(base * 1.25));
            int qty = 1 + rng.nextInt(5);
            UUID orderId = UUID.nameUUIDFromBytes((playerId + ":" + bucket + ":" + item.getItemCode()).getBytes());

            orders.add(new VillagerOrderResponse(
                    orderId,
                    villagerName,
                    villagerCode,
                    item.getItemCode(),
                    item.getName(),
                    qty,
                    unitPrice,
                    unitPrice * qty,
                    "Đơn đặt mua " + qty + "x " + item.getName(),
                    expiresAt
            ));
        }
        return orders;
    }

    @Override
    @Transactional
    public NpcTradeResponse fulfillVillagerOrder(UUID playerId, UUID orderId, FulfillVillagerOrderRequest request) {
        String code = request.itemCode().trim();
        ItemCatalog item = itemCatalogRepository.findById(code)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.ITEM_NOT_FOUND, "Item not found: " + code));
        if (!Boolean.TRUE.equals(item.getIsActive()) || !Boolean.TRUE.equals(item.getIsTradable())) {
            throw new BusinessException(CommonErrorCode.ITEM_NOT_TRADABLE, "Item is not tradable: " + code);
        }

        MarketTicker ticker = tickerRepository.findById(code).orElse(null);
        long base = ticker != null ? ticker.getCurrentPrice() : Math.max(10L, item.getBaseValue());
        long unitPrice = Math.max(5L, Math.round(base * 1.25));
        long totalPrice = unitPrice * request.quantity();

        UUID txRef = orderId != null ? orderId : UUID.randomUUID();
        ReserveOutcome outcome = inventoryService.reserveItems(
                playerId,
                List.of(new ItemQuantity(code, request.quantity())),
                txRef,
                ReservationReason.TRADE_OFFER
        );
        if (!outcome.success()) {
            throw new BusinessException(CommonErrorCode.INSUFFICIENT_ITEMS,
                    "Bạn không đủ " + item.getName() + " để giao cho dân làng");
        }

        Wallet wallet = walletRepository.findByPlayerId(playerId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "Wallet not found: " + playerId));
        long balanceAfter = wallet.getCoins() + totalPrice;
        wallet.setCoins(balanceAfter);
        walletRepository.save(wallet);

        walletTransactionRepository.save(WalletTransaction.builder()
                .walletId(wallet.getWalletId())
                .currency(CurrencyType.COIN)
                .amount(totalPrice)
                .type(WalletTransactionType.EARN)
                .balanceAfter(balanceAfter)
                .refType("VILLAGER_ORDER")
                .refId(txRef)
                .build());

        if (ticker != null) {
            ticker.setDemandVolume24h(ticker.getDemandVolume24h() + request.quantity());
            tickerRepository.save(ticker);
        }

        Instant now = Instant.now();
        outboxService.enqueue(KafkaTopics.TRADE_COMPLETED, "TRADE", txRef.toString(),
                new TradeCompletedEvent(UUID.randomUUID(), txRef, txRef, playerId, null,
                        code, request.quantity(), unitPrice, totalPrice, 0L, now));

        log.info("Player {} fulfilled villager order {} ({} x {}) for {} coins", playerId, txRef, request.quantity(), code, totalPrice);
        return new NpcTradeResponse("VILLAGER_ORDER", code, request.quantity(), unitPrice, totalPrice, balanceAfter);
    }

    @Override
    @Transactional
    public NpcTradeResponse fulfillVillagerOrderBundle(UUID playerId, FulfillVillagerBundleRequest request) {
        Map<String, Integer> aggregatedQty = new LinkedHashMap<>();
        long totalPrice = 0L;
        int totalItems = 0;

        for (FulfillVillagerOrderRequest line : request.items()) {
            String code = line.itemCode().trim();
            ItemCatalog item = itemCatalogRepository.findById(code)
                    .orElseThrow(() -> new BusinessException(CommonErrorCode.ITEM_NOT_FOUND, "Item not found: " + code));
            if (!Boolean.TRUE.equals(item.getIsActive()) || !Boolean.TRUE.equals(item.getIsTradable())) {
                throw new BusinessException(CommonErrorCode.ITEM_NOT_TRADABLE, "Item is not tradable: " + code);
            }
            MarketTicker ticker = tickerRepository.findById(code).orElse(null);
            long base = ticker != null ? ticker.getCurrentPrice() : Math.max(10L, item.getBaseValue());
            long unitPrice = Math.max(5L, Math.round(base * 1.25));
            totalPrice += unitPrice * line.quantity();
            totalItems += line.quantity();
            aggregatedQty.merge(code, line.quantity(), Integer::sum);
        }

        UUID txRef = request.bundleId() != null ? request.bundleId() : UUID.randomUUID();
        List<ItemQuantity> toReserve = aggregatedQty.entrySet().stream()
                .map(e -> new ItemQuantity(e.getKey(), e.getValue()))
                .toList();

        ReserveOutcome outcome = inventoryService.reserveItems(playerId, toReserve, txRef, ReservationReason.TRADE_OFFER);
        if (!outcome.success()) {
            throw new BusinessException(CommonErrorCode.INSUFFICIENT_ITEMS,
                    "Bạn chưa có đủ toàn bộ nông sản theo hóa đơn để giao!");
        }

        Wallet wallet = walletRepository.findByPlayerId(playerId)
                .orElseThrow(() -> new BusinessException(CommonErrorCode.RESOURCE_NOT_FOUND, "Wallet not found: " + playerId));
        long balanceAfter = wallet.getCoins() + totalPrice;
        wallet.setCoins(balanceAfter);
        walletRepository.save(wallet);

        walletTransactionRepository.save(WalletTransaction.builder()
                .walletId(wallet.getWalletId())
                .currency(CurrencyType.COIN)
                .amount(totalPrice)
                .type(WalletTransactionType.EARN)
                .balanceAfter(balanceAfter)
                .refType("VILLAGER_BUNDLE")
                .refId(txRef)
                .build());

        Instant now = Instant.now();
        String firstCode = request.items().get(0).itemCode().trim();
        outboxService.enqueue(KafkaTopics.TRADE_COMPLETED, "TRADE", txRef.toString(),
                new TradeCompletedEvent(UUID.randomUUID(), txRef, txRef, playerId, null,
                        firstCode, totalItems, totalPrice / Math.max(1, totalItems), totalPrice, 0L, now));

        log.info("Player {} fulfilled villager bundle {} ({} lines, {} qty) for {} coins",
                playerId, txRef, request.items().size(), totalItems, totalPrice);
        return new NpcTradeResponse("VILLAGER_BUNDLE", firstCode, totalItems,
                totalPrice / Math.max(1, totalItems), totalPrice, balanceAfter);
    }
}

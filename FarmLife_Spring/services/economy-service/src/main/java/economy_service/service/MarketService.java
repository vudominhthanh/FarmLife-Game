package economy_service.service;

import economy_service.dto.*;
import org.springframework.data.domain.Page;
import org.springframework.data.domain.Pageable;

import java.util.List;
import java.util.UUID;

public interface MarketService {
    Page<MarketListingResponse> getActiveListings(String itemCode, Pageable pageable);
    MarketListingResponse createListing(UUID sellerId, MarketListingRequest request);
    MarketOrderResponse buyListing(UUID buyerId, UUID listingId, BuyOrderRequest request);
    void cancelListing(UUID sellerId, UUID listingId);
    List<MarketTickerResponse> getTickers();
    List<PriceCandleResponse> getCandles(String itemCode, int limit);
    List<NpcShopOfferResponse> getNpcOffers(String season);
    NpcVisitorResponse getCurrentNpcVisitor(UUID playerId);
    NpcTradeResponse npcBuy(UUID playerId, NpcTradeRequest request);
    NpcTradeResponse npcSell(UUID playerId, NpcTradeRequest request);
    List<VillagerOrderResponse> getVillagerOrders(UUID playerId);
    NpcTradeResponse fulfillVillagerOrder(UUID playerId, UUID orderId, FulfillVillagerOrderRequest request);
    NpcTradeResponse fulfillVillagerOrderBundle(UUID playerId, FulfillVillagerBundleRequest request);
}

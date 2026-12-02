package commonlib.idempotency;

import commonlib.exception.BusinessException;
import commonlib.exception.CommonErrorCode;
import commonlib.security.ApiHeaders;
import tools.jackson.databind.ObjectMapper;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.aspectj.lang.ProceedingJoinPoint;
import org.aspectj.lang.annotation.Around;
import org.aspectj.lang.annotation.Aspect;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.http.MediaType;
import org.springframework.http.ResponseEntity;
import org.springframework.stereotype.Component;
import org.springframework.web.context.request.RequestContextHolder;
import org.springframework.web.context.request.ServletRequestAttributes;

import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.time.Instant;
import java.util.Optional;
import java.util.UUID;

@Slf4j
@Aspect
@Component
@RequiredArgsConstructor
public class IdempotencyAspect {

    public static final String HEADER_IDEMPOTENCY_KEY = "Idempotency-Key";

    private final IdempotencyKeyRepository idempotencyKeyRepository;
    private final ObjectMapper objectMapper;

    @Around("@annotation(idempotent)")
    public Object handleIdempotency(
            ProceedingJoinPoint joinPoint,
            Idempotent idempotent
    ) throws Throwable {

        ServletRequestAttributes attrs =
                (ServletRequestAttributes) RequestContextHolder.getRequestAttributes();

        if (attrs == null) {
            return joinPoint.proceed();
        }

        HttpServletRequest request = attrs.getRequest();

        String idempKeyHeader = request.getHeader(HEADER_IDEMPOTENCY_KEY);

        if (idempKeyHeader == null || idempKeyHeader.isBlank()) {
            throw new BusinessException(
                    CommonErrorCode.MISSING_IDEMPOTENCY_KEY
            );
        }

        UUID key;
        try {
            key = UUID.fromString(idempKeyHeader.trim());
        } catch (IllegalArgumentException ex) {
            throw new BusinessException(
                    CommonErrorCode.VALIDATION_FAILED,
                    "Header Idempotency-Key must be a valid UUID"
            );
        }

        String playerIdHeader = request.getHeader(ApiHeaders.PLAYER_ID);
        UUID playerId;

        if (playerIdHeader != null && !playerIdHeader.isBlank()) {
            try {
                playerId = UUID.fromString(playerIdHeader.trim());
            } catch (IllegalArgumentException ex) {
                throw new BusinessException(
                        CommonErrorCode.UNAUTHORIZED,
                        "Invalid X-Player-Id header"
                );
            }
        } else {
            playerId = UUID.fromString("00000000-0000-0000-0000-000000000000");
        }

        String endpoint = request.getMethod() + " " + request.getRequestURI();
        if (endpoint.length() > 120) {
            endpoint = endpoint.substring(0, 120);
        }

        String requestHash = computeRequestHash(endpoint, joinPoint.getArgs());

        Optional<IdempotencyKeyEntity> existingOpt =
                idempotencyKeyRepository.findByKeyAndPlayerId(key, playerId);

        if (existingOpt.isPresent()) {
            IdempotencyKeyEntity existing = existingOpt.get();

            if (existing.isInProgress()) {
                throw new BusinessException(
                        CommonErrorCode.IDEMPOTENCY_CONFLICT
                );
            }

            if (existing.getRequestHash() != null && !existing.getRequestHash().equals(requestHash)) {
                throw new BusinessException(
                        CommonErrorCode.IDEMPOTENCY_CONFLICT,
                        "Idempotency-Key reused with different request payload"
                );
            }

            int statusCode = existing.getResponseStatus() != null ? existing.getResponseStatus() : 200;
            String body = existing.getResponseBody();

            return ResponseEntity.status(statusCode)
                    .contentType(MediaType.APPLICATION_JSON)
                    .body(body);
        }

        Instant now = Instant.now();

        IdempotencyKeyEntity record = IdempotencyKeyEntity.builder()
                .key(key)
                .playerId(playerId)
                .endpoint(endpoint)
                .requestHash(requestHash)
                .responseStatus(null)
                .createdAt(now)
                .expiresAt(now.plusSeconds(idempotent.ttlSeconds()))
                .build();

        try {
            idempotencyKeyRepository.saveAndFlush(record);
        } catch (DataIntegrityViolationException ex) {
            throw new BusinessException(
                    CommonErrorCode.IDEMPOTENCY_CONFLICT
            );
        }

        try {
            Object result = joinPoint.proceed();

            Object bodyToSerialize =
                    result instanceof ResponseEntity<?> responseEntity
                            ? responseEntity.getBody()
                            : result;

            int statusCode =
                    result instanceof ResponseEntity<?> responseEntity
                            ? responseEntity.getStatusCode().value()
                            : 200;

            String bodyJson = null;
            if (bodyToSerialize != null) {
                if (bodyToSerialize instanceof String s) {
                    bodyJson = s;
                } else {
                    bodyJson = objectMapper.writeValueAsString(bodyToSerialize);
                }
            }

            record.setResponseStatus((short) statusCode);
            record.setResponseBody(bodyJson);

            idempotencyKeyRepository.save(record);

            return result;

        } catch (Throwable ex) {
            try {
                idempotencyKeyRepository.delete(record);
            } catch (Exception deleteEx) {
                log.warn("Failed to delete in-progress idempotency key {}", key, deleteEx);
            }
            throw ex;
        }
    }

    private String computeRequestHash(String endpoint, Object[] args) {
        try {
            MessageDigest digest = MessageDigest.getInstance("SHA-256");
            digest.update(endpoint.getBytes(StandardCharsets.UTF_8));
            if (args != null && args.length > 0) {
                for (Object arg : args) {
                    if (arg != null && !(arg instanceof HttpServletRequest) && !(arg instanceof HttpServletResponse)) {
                        digest.update(objectMapper.writeValueAsBytes(arg));
                    }
                }
            }
            byte[] hash = digest.digest();
            StringBuilder sb = new StringBuilder();
            for (byte b : hash) {
                sb.append(String.format("%02x", b));
            }
            return sb.toString();
        } catch (Exception e) {
            return "HASH_FALLBACK_" + UUID.randomUUID();
        }
    }
}

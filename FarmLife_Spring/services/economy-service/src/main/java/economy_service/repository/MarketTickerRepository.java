package economy_service.repository;

import economy_service.entity.MarketTicker;
import org.springframework.data.jpa.repository.JpaRepository;

public interface MarketTickerRepository extends JpaRepository<MarketTicker, String> {}

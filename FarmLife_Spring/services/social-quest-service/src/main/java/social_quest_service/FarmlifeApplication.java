package social_quest_service;

import org.springframework.boot.SpringApplication;
import org.springframework.boot.autoconfigure.SpringBootApplication;
import org.springframework.boot.persistence.autoconfigure.EntityScan;
import org.springframework.data.jpa.repository.config.EnableJpaRepositories;
import org.springframework.scheduling.annotation.EnableScheduling;

@SpringBootApplication(scanBasePackages = {"social_quest_service", "commonlib"})
@EnableJpaRepositories(basePackages = {
        "social_quest_service.repository",
        "commonlib.idempotency"
})
@EntityScan(basePackages = {
        "social_quest_service.entity",
        "commonlib.idempotency"
})
@EnableScheduling
public class FarmlifeApplication {

	public static void main(String[] args) {
		SpringApplication.run(FarmlifeApplication.class, args);
	}

}

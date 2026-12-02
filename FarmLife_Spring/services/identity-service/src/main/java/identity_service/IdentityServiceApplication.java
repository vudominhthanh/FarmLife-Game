package identity_service;

import org.springframework.boot.SpringApplication;
import org.springframework.boot.autoconfigure.SpringBootApplication;
import org.springframework.boot.persistence.autoconfigure.EntityScan;
import org.springframework.data.jpa.repository.config.EnableJpaRepositories;
import org.springframework.scheduling.annotation.EnableScheduling;

@SpringBootApplication(scanBasePackages = {
        "identity_service",
        "commonlib"
})
@EnableJpaRepositories(basePackages = {
        "identity_service.repository",
        "commonlib.idempotency"
})
@EntityScan(basePackages = {
        "identity_service.entity",
        "commonlib.idempotency"
})
@EnableScheduling
public class IdentityServiceApplication {
    public static void main(String[] args) {
        SpringApplication.run(IdentityServiceApplication.class, args);
    }
}

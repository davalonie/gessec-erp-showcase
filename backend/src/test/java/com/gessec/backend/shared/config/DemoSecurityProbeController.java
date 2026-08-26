package com.gessec.backend.shared.config;

import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/v1/security-probe")
class DemoSecurityProbeController {

    @GetMapping
    ResponseEntity<Void> read() {
        return ResponseEntity.ok().build();
    }

    @PostMapping
    ResponseEntity<Void> write() {
        return ResponseEntity.noContent().build();
    }
}

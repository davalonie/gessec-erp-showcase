package com.gessec.backend.shared.security.auth;

import io.swagger.v3.oas.annotations.Operation;
import jakarta.validation.Valid;
import lombok.RequiredArgsConstructor;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.security.authentication.AnonymousAuthenticationToken;
import org.springframework.security.core.Authentication;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;


@RequiredArgsConstructor
@RestController
@RequestMapping("/api/v1/auth")
public class AuthController {

    private final AuthService authService;
    private final LoginRateLimiter loginRateLimiter;

    @Operation(
            summary = "Iniciar sesión",
            description = "Valida las credenciales y devuelve el JWT que debe utilizarse como Bearer token.",
            security = {}
    )
    @PostMapping("/login")
    public ResponseEntity<LoginResponse> login(@Valid @RequestBody LoginRequest loginRequest) {
        loginRateLimiter.check(loginRequest.getUsername());
        return ResponseEntity.ok(authService.login(loginRequest));
    }

    @Operation(
            summary = "Comprobar la sesión",
            description = "Confirma que el JWT autenticado continúa siendo válido."
    )
    @GetMapping("/session")
    public ResponseEntity<Void> session() {
        return ResponseEntity.noContent().build();
    }

    /**
     * Cambio de contraseña del usuario autenticado (autoservicio). Requiere un
     * token válido: el principal se toma del contexto de seguridad.
     */
    @Operation(
            summary = "Cambiar la contraseña",
            description = "Cambia la contraseña de la cuenta asociada al JWT autenticado."
    )
    @PostMapping("/change-password")
    public ResponseEntity<Void> changePassword(@Valid @RequestBody ChangePasswordRequest request,
                                               Authentication authentication) {
        if (authentication == null
                || !authentication.isAuthenticated()
                || authentication instanceof AnonymousAuthenticationToken) {
            return ResponseEntity.status(HttpStatus.UNAUTHORIZED).build();
        }

        authService.changePassword(authentication.getName(), request.getNuevaContrasena());

        return ResponseEntity.noContent().build();
    }

    @Operation(
            summary = "Cerrar todas las sesiones",
            description = "Invalida todos los JWT emitidos anteriormente para la cuenta autenticada."
    )
    @PostMapping("/logout")
    public ResponseEntity<Void> logout(Authentication authentication) {
        if (authentication == null
                || !authentication.isAuthenticated()
                || authentication instanceof AnonymousAuthenticationToken) {
            return ResponseEntity.status(HttpStatus.UNAUTHORIZED).build();
        }
        authService.logout(authentication.getName());
        return ResponseEntity.noContent().build();
    }

}

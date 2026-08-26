package com.gessec.backend.shared.security.auth;

import com.gessec.backend.modules.cuenta.domain.CuentaEntity;
import com.gessec.backend.modules.cuenta.repository.CuentaRepository;
import com.gessec.backend.shared.security.jwt.JwtService;
import lombok.RequiredArgsConstructor;
import org.springframework.security.authentication.AuthenticationManager;
import org.springframework.security.authentication.UsernamePasswordAuthenticationToken;
import org.springframework.security.core.userdetails.UserDetails;
import org.springframework.security.core.userdetails.UserDetailsService;
import org.springframework.security.core.userdetails.UsernameNotFoundException;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.stereotype.Service;

import java.time.Instant;
import java.time.Clock;
@RequiredArgsConstructor
@Service
public class AuthService {


    private final AuthenticationManager authenticationManager;
    private final UserDetailsService userDetailsService;
    private final JwtService jwtService;
    private final CuentaRepository cuentaRepository;
    private final PasswordEncoder passwordEncoder;
    private final Clock clock;


    public LoginResponse login(LoginRequest request) {
        // 1. valida credenciales (lanza excepción si son malas)
        authenticationManager.authenticate(
                new UsernamePasswordAuthenticationToken(request.getUsername(), request.getPassword())
        );

        // 2. si llegamos aquí, son correctas → cargar el usuario
        UserDetails userDetails = userDetailsService.loadUserByUsername(request.getUsername());

        // 3. generar el token
        String token = jwtService.generateToken(userDetails);

        // 4. ¿debe cambiar la contraseña en el primer acceso?
        boolean cambiar = cuentaRepository.findByUsername(request.getUsername())
                .map(CuentaEntity::getCambiarContraseña)
                .orElse(false);

        // 5. devolverlo envuelto
        return LoginResponse.builder()
                .token(token)
                .cambiarContrasena(cambiar)
                .build();
    }

    /**
     * Cambia la contraseña del usuario autenticado y desactiva el flag de
     * "cambiar contraseña". Es autoservicio: cada usuario cambia la suya.
     */
    public void changePassword(String username, String nuevaContrasena) {
        CuentaEntity cuenta = cuentaRepository.findByUsername(username)
                .orElseThrow(() -> new UsernameNotFoundException("Usuario no encontrado"));

        cuenta.setPassword(passwordEncoder.encode(nuevaContrasena));
        cuenta.setCambiarContraseña(false);
        cuenta.setTokensValidosDesde(clock.instant());

        cuentaRepository.save(cuenta);
    }

    public void logout(String username) {
        CuentaEntity cuenta = cuentaRepository.findByUsername(username)
                .orElseThrow(() -> new UsernameNotFoundException("Usuario no encontrado"));
        cuenta.setTokensValidosDesde(clock.instant());
        cuentaRepository.save(cuenta);
    }


}

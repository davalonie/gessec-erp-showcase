package com.gessec.backend.shared.config;

import com.gessec.backend.shared.security.RestAccessDeniedHandler;
import com.gessec.backend.shared.security.RestAuthenticationEntryPoint;
import lombok.RequiredArgsConstructor;
import org.springframework.core.annotation.Order;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.security.authentication.AuthenticationManager;
import org.springframework.security.config.annotation.authentication.configuration.AuthenticationConfiguration;
import org.springframework.security.config.annotation.web.builders.HttpSecurity;
import org.springframework.security.config.annotation.web.configuration.EnableWebSecurity;
import org.springframework.security.config.http.SessionCreationPolicy;
import org.springframework.security.config.Customizer;
import org.springframework.web.cors.CorsConfiguration;
import org.springframework.web.cors.UrlBasedCorsConfigurationSource;
import org.springframework.web.cors.CorsConfigurationSource;
import org.springframework.beans.factory.annotation.Value;
import java.util.Arrays;
import java.util.List;
import org.springframework.security.crypto.bcrypt.BCryptPasswordEncoder;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.security.web.SecurityFilterChain;
import org.springframework.security.web.authentication.UsernamePasswordAuthenticationFilter;
import org.springframework.boot.web.servlet.FilterRegistrationBean;

import static org.springframework.http.HttpMethod.DELETE;
import static org.springframework.http.HttpMethod.GET;
import static org.springframework.http.HttpMethod.PATCH;
import static org.springframework.http.HttpMethod.POST;
import static org.springframework.http.HttpMethod.PUT;

@RequiredArgsConstructor
@Configuration
@EnableWebSecurity
public class SecurityConfig {

    @Value("${websocket.allowed-origins}")
    private String allowedOrigins;

    private static final String[] RECURSOS_ADMINISTRATIVOS = {
            "/api/v1/cuentas/**",
            "/api/v1/empleados/**",
            "/api/v1/vehiculos/**",
            "/api/v1/contratos/**",
            "/api/v1/urbanizaciones/**",
            "/api/v1/zonas/**",
            "/api/v1/zonas-comunes/**",
            "/api/v1/residencias/**",
            "/api/v1/residentes/**",
            "/api/v1/alarmas/**",
            "/api/v1/turnos/**",
            "/api/v1/habilitaciones/**",
            "/api/v1/disponibilidades/**"
    };

    private final JwtAuthenticacionFilter jwtAuthFilter;
    private final RestAuthenticationEntryPoint authenticationEntryPoint;
    private final RestAccessDeniedHandler accessDeniedHandler;
    private final AuditAndIdempotencyFilter auditAndIdempotencyFilter;

    @Bean
    FilterRegistrationBean<AuditAndIdempotencyFilter> disableAutomaticAuditFilter(
            AuditAndIdempotencyFilter filter) {
        FilterRegistrationBean<AuditAndIdempotencyFilter> registration = new FilterRegistrationBean<>(filter);
        registration.setEnabled(false);
        return registration;
    }

    @Bean
    public AuthenticationManager authenticationManager(AuthenticationConfiguration configuration) throws Exception{
        return configuration.getAuthenticationManager();
    }

    @Bean
    public PasswordEncoder bCrypt(){
        return new BCryptPasswordEncoder();
    }


    @Bean
    @Order(1)
    public SecurityFilterChain swaggerFilterChain(HttpSecurity http) throws Exception {
        http.securityMatcher("/swagger-ui/**", "/swagger-ui.html", "/v3/api-docs/**")
                .csrf(csrf -> csrf.disable())
                .authorizeHttpRequests(auth -> auth
                        .anyRequest().hasRole("ADMIN")
                )
                .httpBasic(Customizer.withDefaults())
                .sessionManagement(sm -> sm.sessionCreationPolicy(SessionCreationPolicy.STATELESS));

        return http.build();
    }

    @Bean
    @Order(2)
    public SecurityFilterChain apiFilterChain(HttpSecurity http) throws Exception {
        http.csrf(csrf -> csrf.disable()).cors(Customizer.withDefaults())
                .authorizeHttpRequests(auth -> auth
                        .requestMatchers("/actuator/health", "/actuator/health/**").permitAll()
                        .requestMatchers("/actuator/prometheus").permitAll()
                        .requestMatchers("/error").permitAll()
                        .requestMatchers("/api/v1/auth/login").permitAll()
                        // El upgrade HTTP no transporta la identidad de forma
                        // portable. STOMP CONNECT exige un ticket efímero y de
                        // un solo uso emitido por /api/v1/websocket/ticket.
                        .requestMatchers("/ws", "/ws/**").permitAll()
                        .requestMatchers(GET, "/api/v1/*/inactivos", "/api/v1/*/*/estado-baja").hasRole("ADMIN")
                        .requestMatchers(PATCH, "/api/v1/*/*/reactivar").hasRole("ADMIN")
                        .requestMatchers("/api/v1/cuentas", "/api/v1/cuentas/**").hasRole("ADMIN")
                        // La cuenta pública de demostración puede recibir eventos en
                        // tiempo real, pero no ejecutar ninguna otra operación mutante.
                        .requestMatchers(POST, "/api/v1/websocket/ticket")
                        .hasAnyRole("DEMO", "OPERADOR", "JEFE_SEGURIDAD", "ADMIN")
                        .requestMatchers(POST, "/api/v1/alarmas/**").hasAnyRole("ADMIN", "JEFE_SEGURIDAD")
                        .requestMatchers(PUT, "/api/v1/alarmas/**").hasAnyRole("ADMIN", "JEFE_SEGURIDAD")
                        .requestMatchers(PATCH, "/api/v1/alarmas/**").hasAnyRole("ADMIN", "JEFE_SEGURIDAD")
                        .requestMatchers(DELETE, "/api/v1/alarmas/**").hasAnyRole("ADMIN", "JEFE_SEGURIDAD")
                        // Los operadores pueden consultar catálogos, pero sus mutaciones
                        // son administrativas. Las rutas operativas siguen disponibles.
                        .requestMatchers(POST, RECURSOS_ADMINISTRATIVOS).hasRole("ADMIN")
                        .requestMatchers(PUT, RECURSOS_ADMINISTRATIVOS).hasRole("ADMIN")
                        .requestMatchers(PATCH, RECURSOS_ADMINISTRATIVOS).hasRole("ADMIN")
                        .requestMatchers(DELETE, RECURSOS_ADMINISTRATIVOS).hasRole("ADMIN")
                        // JEFE_SEGURIDAD opera el centro de control, pero no administra
                        // cuentas, empleados ni contratos (protegidos arriba).
                        .requestMatchers(GET, "/api/v1/**")
                        .hasAnyRole("DEMO", "OPERADOR", "JEFE_SEGURIDAD", "ADMIN")
                        .requestMatchers("/api/v1/**")
                        .hasAnyRole("OPERADOR", "JEFE_SEGURIDAD", "ADMIN")
                        .requestMatchers("/**").authenticated()
                        .anyRequest().authenticated()
                )
                .exceptionHandling(exceptions -> exceptions
                        .authenticationEntryPoint(authenticationEntryPoint)
                        .accessDeniedHandler(accessDeniedHandler))
                .sessionManagement(sm -> sm.sessionCreationPolicy(SessionCreationPolicy.STATELESS))
                .addFilterBefore(jwtAuthFilter, UsernamePasswordAuthenticationFilter.class)
                .addFilterAfter(auditAndIdempotencyFilter, JwtAuthenticacionFilter.class);

        return http.build();
    }

    @Bean
    CorsConfigurationSource corsConfigurationSource() {
        CorsConfiguration config = new CorsConfiguration();
        config.setAllowedOrigins(Arrays.stream(allowedOrigins.split(",")).map(String::trim).toList());
        config.setAllowedMethods(List.of("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS"));
        config.setAllowedHeaders(List.of("Authorization", "Content-Type", "Idempotency-Key", "X-Correlation-ID"));
        config.setExposedHeaders(List.of("X-Correlation-ID", "Content-Disposition", "Retry-After"));
        config.setAllowCredentials(false);
        UrlBasedCorsConfigurationSource source = new UrlBasedCorsConfigurationSource();
        source.registerCorsConfiguration("/api/**", config);
        return source;
    }

}

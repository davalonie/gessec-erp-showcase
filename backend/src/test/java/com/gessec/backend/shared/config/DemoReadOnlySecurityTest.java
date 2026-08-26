package com.gessec.backend.shared.config;

import com.gessec.backend.shared.security.RestAccessDeniedHandler;
import com.gessec.backend.shared.security.RestAuthenticationEntryPoint;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.webmvc.test.autoconfigure.WebMvcTest;
import org.springframework.context.annotation.Import;
import org.springframework.test.context.bean.override.mockito.MockitoBean;
import org.springframework.test.web.servlet.MockMvc;

import static org.mockito.ArgumentMatchers.any;
import static org.mockito.Mockito.doAnswer;
import static org.springframework.security.test.web.servlet.request.SecurityMockMvcRequestPostProcessors.user;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.get;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.post;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

@WebMvcTest(
        controllers = DemoSecurityProbeController.class,
        properties = "websocket.allowed-origins=http://localhost")
@Import(SecurityConfig.class)
class DemoReadOnlySecurityTest {

    @Autowired
    private MockMvc mockMvc;

    @MockitoBean
    private RateLimitFilter rateLimitFilter;

    @MockitoBean
    private JwtAuthenticacionFilter jwtFilter;

    @MockitoBean
    private AuditAndIdempotencyFilter auditFilter;

    @MockitoBean
    private RestAuthenticationEntryPoint authenticationEntryPoint;

    @MockitoBean
    private RestAccessDeniedHandler accessDeniedHandler;

    @BeforeEach
    void filtersContinueChain() throws Exception {
        doAnswer(invocation -> {
            invocation.getArgument(2, jakarta.servlet.FilterChain.class)
                    .doFilter(invocation.getArgument(0), invocation.getArgument(1));
            return null;
        }).when(rateLimitFilter).doFilter(any(), any(), any());
        doAnswer(invocation -> {
            invocation.getArgument(2, jakarta.servlet.FilterChain.class)
                    .doFilter(invocation.getArgument(0), invocation.getArgument(1));
            return null;
        }).when(jwtFilter).doFilter(any(), any(), any());
        doAnswer(invocation -> {
            invocation.getArgument(2, jakarta.servlet.FilterChain.class)
                    .doFilter(invocation.getArgument(0), invocation.getArgument(1));
            return null;
        }).when(auditFilter).doFilter(any(), any(), any());
        doAnswer(invocation -> {
            invocation.getArgument(1, jakarta.servlet.http.HttpServletResponse.class).setStatus(403);
            return null;
        }).when(accessDeniedHandler).handle(any(), any(), any());
    }

    @Test
    void demoPuedeConsultar() throws Exception {
        mockMvc.perform(get("/api/v1/security-probe").with(user("demo").roles("DEMO")))
                .andExpect(status().isOk());
    }

    @Test
    void demoNoPuedeModificar() throws Exception {
        mockMvc.perform(post("/api/v1/security-probe").with(user("demo").roles("DEMO")))
                .andExpect(status().isForbidden());
    }
}

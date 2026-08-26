package com.gessec.backend.shared.security.user;

import com.gessec.backend.modules.cuenta.domain.CuentaEntity;
import lombok.RequiredArgsConstructor;
import org.jspecify.annotations.Nullable;
import org.springframework.security.core.GrantedAuthority;
import org.springframework.security.core.authority.SimpleGrantedAuthority;
import org.springframework.security.core.userdetails.UserDetails;

import java.util.Collection;
import java.time.Instant;
import java.util.List;

@RequiredArgsConstructor
public class GessecUserDetails implements UserDetails {

    private final CuentaEntity cuentaEntity;

    @Override
    public Collection<? extends GrantedAuthority> getAuthorities() {
        return List.of(new SimpleGrantedAuthority(cuentaEntity.getAuthority().name()));
    }

    @Override
    public @Nullable String getPassword() {
        return cuentaEntity.getPassword();
    }

    @Override
    public String getUsername() {
        return cuentaEntity.getUsername();
    }


    @Override
    public boolean isEnabled() {
        return cuentaEntity.getActiva();
    }

    public Instant getTokensValidosDesde() {
        return cuentaEntity.getTokensValidosDesde();
    }
}

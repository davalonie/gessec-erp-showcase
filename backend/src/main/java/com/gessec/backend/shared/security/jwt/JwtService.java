package com.gessec.backend.shared.security.jwt;

import com.gessec.backend.shared.security.user.GessecUserDetails;
import io.jsonwebtoken.Claims;
import io.jsonwebtoken.Jwts;
import io.jsonwebtoken.io.Decoders;
import io.jsonwebtoken.security.Keys;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.security.core.GrantedAuthority;
import org.springframework.security.core.userdetails.UserDetails;
import org.springframework.stereotype.Service;

import javax.crypto.SecretKey;
import java.util.Date;
import java.util.UUID;

@Service
public class JwtService {

    private final SecretKey signingKey;
    private final long expiration;
    private final String issuer;
    private final String audience;

    public JwtService(@Value("${jwt.secret}") String encodedKey,
                      @Value("${jwt.expiration}") long expiration,
                      @Value("${jwt.issuer}") String issuer,
                      @Value("${jwt.audience}") String audience) {
        byte[] decoded;
        try {
            decoded = Decoders.BASE64.decode(encodedKey);
        } catch (RuntimeException exc) {
            throw new IllegalStateException("jwt.secret debe ser Base64 válido", exc);
        }
        if (decoded.length < 32) throw new IllegalStateException("jwt.secret debe contener al menos 256 bits");
        if (expiration <= 0 || issuer.isBlank() || audience.isBlank()) {
            throw new IllegalStateException("La configuración JWT no es válida");
        }
        this.signingKey = Keys.hmacShaKeyFor(decoded);
        this.expiration = expiration;
        this.issuer = issuer;
        this.audience = audience;
    }

    public String generateToken(UserDetails userDetails) {
        Date ahora = new Date();
        Date expiracion = new Date();
        expiracion.setTime((ahora.getTime()+expiration));


        String rol = userDetails.getAuthorities().stream()
                .findFirst()
                .map(GrantedAuthority::getAuthority)
                .orElse(null);

        return Jwts.builder()
                .subject(userDetails.getUsername())
                .issuer(issuer)
                .audience().add(audience).and()
                .id(UUID.randomUUID().toString())
                .claim("rol", rol)
                .issuedAt(ahora)
                .expiration(expiracion)
                .claim("token_version", 1)
                .signWith(signingKey)
                .compact();
    }

    public String extractUsername(String token) {
        return extractAllClaims(token).getSubject();
    }

    public boolean isTokenExpired(String token){
        return extractAllClaims(token).getExpiration().before(new Date());
    }

    public boolean isTokenValid(String token, UserDetails userDetails) {
        if(!userDetails.isEnabled()) return false;

        Claims claims = extractAllClaims(token);

        if (claims.getIssuedAt() == null || claims.getExpiration() == null
                || claims.getSubject() == null || claims.get("rol", String.class) == null
                || !Integer.valueOf(1).equals(claims.get("token_version", Integer.class))) return false;

        if(!userDetails.getUsername().equals(claims.getSubject())) return false;

        if (!issuer.equals(claims.getIssuer()) || claims.getAudience() == null
                || !claims.getAudience().contains(audience)) return false;

        if(claims.getExpiration().before(new Date())) return false;

        if (userDetails instanceof GessecUserDetails gessecUser
                && claims.getIssuedAt().toInstant().plusSeconds(30)
                .isBefore(gessecUser.getTokensValidosDesde())) return false;

        return true;
    }

    private Claims extractAllClaims(String token) {
        return Jwts.parser()
                .verifyWith(signingKey)
                .clockSkewSeconds(30)
                .build()
                .parseSignedClaims(token)
                .getPayload();
    }

}

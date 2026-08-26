package com.gessec.backend.modules.cuenta.domain;

import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.*;
import lombok.AllArgsConstructor;
import lombok.Builder;
import lombok.Data;
import lombok.NoArgsConstructor;
import org.hibernate.annotations.ColumnDefault;

import java.time.Instant;


@Data
@AllArgsConstructor
@NoArgsConstructor
@Builder
@Entity
@Table(name = "cuentas")
public class CuentaEntity
        implements EntityInterface<Long> {

    @Id
    @GeneratedValue(strategy = GenerationType.SEQUENCE, generator = "cuenta_id_seq")
    @SequenceGenerator(
            name = "cuenta_id_seq",
            sequenceName = "cuenta_id_seq",
            allocationSize = 1
    )
    private Long id;

    @Column(name = "username", nullable = false, unique = true, length = 30)
    private String username;

    @Column(name = "password", nullable = false, length = 150)
    private String password;

    @Column(name = "activa", nullable = false)
    @ColumnDefault("true")
    @Builder.Default
    private Boolean activa = true;

    @Column(name = "cambiar_contraseña", nullable = false)
    @ColumnDefault("true")
    @Builder.Default
    private Boolean cambiarContraseña = true;

    @Enumerated(EnumType.STRING)
    @Column(name = "authority", nullable = false, length = 30)
    private Rol authority;

    @Column(name = "tokens_validos_desde", nullable = false)
    @Builder.Default
    private Instant tokensValidosDesde = Instant.EPOCH;

    @OneToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "empleado_id")
    private EmpleadoEntity empleado;

}

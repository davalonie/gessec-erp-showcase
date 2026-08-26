package com.gessec.backend.modules.zona.domain;

import com.gessec.backend.shared.utils.commoninterfaces.EntityInterface;
import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Table;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;
import lombok.AllArgsConstructor;
import lombok.experimental.SuperBuilder;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@SuperBuilder
@Entity
@Table(name = "residencias")
public class ResidenciaEntity
        extends ZonaEntity
        implements EntityInterface<Long> {

    @Column(name = "direccion", nullable = false, length = 100)
    private String direccion;
}
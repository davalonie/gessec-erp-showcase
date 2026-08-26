package com.gessec.backend.modules.empleado.controller;

import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.modules.empleado.dto.EmpleadoCreateDto;
import com.gessec.backend.modules.empleado.dto.EmpleadoDto;
import com.gessec.backend.modules.empleado.dto.EmpleadoUpdateDto;
import com.gessec.backend.modules.empleado.service.EmpleadoService;
import com.gessec.backend.shared.utils.commonabstracts.AbstractController;

import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;


@RestController
@RequestMapping("/api/v1/empleados")
public class EmpleadoController
        extends AbstractController<EmpleadoEntity, EmpleadoDto, EmpleadoCreateDto, EmpleadoUpdateDto, Long> {

    public EmpleadoController(EmpleadoService service) {
        super(service);
    }

}

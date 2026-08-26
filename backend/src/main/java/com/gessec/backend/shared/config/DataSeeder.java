package com.gessec.backend.shared.config;

import com.gessec.backend.modules.alarma.domain.AlarmaEntity;
import com.gessec.backend.modules.alarma.domain.TipoAlarma;
import com.gessec.backend.modules.alarma.repository.AlarmaRepository;
import com.gessec.backend.modules.alarmaactiva.domain.AlarmaActivaEntity;
import com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion;
import com.gessec.backend.modules.alarmaactiva.repository.AlarmaActivaRepository;
import com.gessec.backend.modules.contrato.domain.ContratoEntity;
import com.gessec.backend.modules.contrato.repository.ContratoRepository;
import com.gessec.backend.modules.cuenta.domain.CuentaEntity;
import com.gessec.backend.modules.cuenta.domain.Rol;
import com.gessec.backend.modules.cuenta.repository.CuentaRepository;
import com.gessec.backend.modules.disponibilidad.domain.DisponibilidadEntity;
import com.gessec.backend.modules.disponibilidad.domain.TipoDisponibilidad;
import com.gessec.backend.modules.disponibilidad.repository.DisponibilidadRepository;
import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.modules.empleado.domain.TipoEmpleado;
import com.gessec.backend.modules.empleado.repository.EmpleadoRepository;
import com.gessec.backend.modules.habilitacion.domain.HabilitacionEntity;
import com.gessec.backend.modules.habilitacion.repository.HabilitacionRepository;
import com.gessec.backend.modules.incidencia.domain.IncidenciaEntity;
import com.gessec.backend.modules.incidencia.domain.TipoIncidencia;
import com.gessec.backend.modules.incidencia.repository.IncidenciaRepository;
import com.gessec.backend.modules.patrulla.domain.PatrullaEntity;
import com.gessec.backend.modules.patrulla.repository.PatrullaRepository;
import com.gessec.backend.modules.turno.domain.TipoTurno;
import com.gessec.backend.modules.turno.domain.TurnoEntity;
import com.gessec.backend.modules.turno.repository.TurnoRepository;
import com.gessec.backend.modules.urbanizacion.domain.UrbanizacionEntity;
import com.gessec.backend.modules.urbanizacion.repository.UrbanizacionRepository;
import com.gessec.backend.modules.vehiculos.domain.VehiculoEntity;
import com.gessec.backend.modules.vehiculos.repository.VehiculoRepository;
import com.gessec.backend.modules.zona.domain.ResidenciaEntity;
import com.gessec.backend.modules.zona.domain.ZonaComunEntity;
import com.gessec.backend.modules.zona.repository.ResidenciaRepository;
import com.gessec.backend.modules.zona.repository.ZonaComunRepository;
import lombok.RequiredArgsConstructor;
import org.springframework.boot.CommandLineRunner;
import org.springframework.core.annotation.Order;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.stereotype.Component;
import org.springframework.boot.autoconfigure.condition.ConditionalOnProperty;

import java.time.LocalDate;
import java.time.LocalDateTime;
import java.time.LocalTime;
import java.util.ArrayList;
import java.util.List;

@RequiredArgsConstructor
@Component
@Order(2)
@ConditionalOnProperty(name = "app.demo.seed-enabled", havingValue = "true")
public class DataSeeder implements CommandLineRunner {

    private final UrbanizacionRepository urbanizacionRepository;
    private final ResidenciaRepository residenciaRepository;
    private final ZonaComunRepository zonaComunRepository;
    private final ContratoRepository contratoRepository;
    private final EmpleadoRepository empleadoRepository;
    private final VehiculoRepository vehiculoRepository;
    private final TurnoRepository turnoRepository;
    private final AlarmaRepository alarmaRepository;
    private final AlarmaActivaRepository alarmaActivaRepository;
    private final CuentaRepository cuentaRepository;
    private final HabilitacionRepository habilitacionRepository;
    private final DisponibilidadRepository disponibilidadRepository;
    private final PatrullaRepository patrullaRepository;
    private final IncidenciaRepository incidenciaRepository;
    private final PasswordEncoder passwordEncoder;
    private final java.time.Clock clock;

    @Override
    public void run(String... args) {
        if (urbanizacionRepository.count() > 0) return;

        LocalDate hoy = LocalDate.now(clock);

        // =====================  URBANIZACIONES (10)  =====================

        UrbanizacionEntity limones  = save("Residencial Los Limones");
        UrbanizacionEntity mirador  = save("Mirador del Valle");
        UrbanizacionEntity sierra   = save("Parque de la Sierra");
        UrbanizacionEntity olivos   = save("Jardines del Olivo");
        UrbanizacionEntity lago     = save("Residencial Lago Azul");
        UrbanizacionEntity encinas  = save("Las Encinas");
        UrbanizacionEntity pinos    = save("Altos del Pinar");
        UrbanizacionEntity naranja  = save("Huerta del Naranjo");
        UrbanizacionEntity colina   = save("Monte de la Colina");
        UrbanizacionEntity rio      = save("Ribera del Río");

        // =====================  RESIDENCIAS Y ZONAS COMUNES  =====================

        List<ResidenciaEntity> todasResidencias = new ArrayList<>();

        crearResidencias(todasResidencias, limones,
                "Calle Mayor 12", "Calle Olmo 3", "Calle Pino 7", "Calle Cedro 15",
                "Avda. Los Limones 1", "Avda. Los Limones 2", "Calle Almendro 5", "Calle Sauce 9",
                "Calle Roble 4", "Plaza Central 1", "Calle Abedul 6", "Calle Fresno 11");
        crearZonasComunes(limones, "Piscina comunitaria", "Zona infantil", "Garaje subterráneo");

        crearResidencias(todasResidencias, mirador,
                "Avda. del Pinar 8", "Calle Vista 2", "Calle Mirador 14", "Calle Panorámica 3",
                "Calle Horizonte 7", "Calle Cima 1", "Calle Ladera 9", "Calle Barranco 5",
                "Calle Cumbre 11", "Calle Atalaya 6");
        crearZonasComunes(mirador, "Garaje comunitario", "Pista de pádel");

        crearResidencias(todasResidencias, sierra,
                "Calle del Bosque 1", "Calle del Bosque 2", "Calle Pinares 5", "Calle Hayedo 3",
                "Calle Encinar 7", "Calle Robledal 4", "Calle Castañar 9", "Calle Abetal 6");
        crearZonasComunes(sierra, "Área de barbacoa", "Salón social");

        crearResidenciasNumeradas(todasResidencias, olivos, "Calle Olivo", 15);
        crearZonasComunes(olivos, "Piscina climatizada", "Gimnasio", "Sala de reuniones");

        crearResidenciasNumeradas(todasResidencias, lago, "Paseo del Lago", 10);
        crearZonasComunes(lago, "Embarcadero", "Zona de pesca");

        crearResidenciasNumeradas(todasResidencias, encinas, "Camino de la Encina", 6);
        crearZonasComunes(encinas, "Parque canino");

        crearResidenciasNumeradas(todasResidencias, pinos, "Calle del Pino", 9);
        crearZonasComunes(pinos, "Zona deportiva", "Sala polivalente");

        crearResidenciasNumeradas(todasResidencias, naranja, "Calle Naranjo", 12);
        crearZonasComunes(naranja, "Piscina exterior", "Parque infantil", "Aparcamiento");

        crearResidenciasNumeradas(todasResidencias, colina, "Camino de la Colina", 7);
        crearZonasComunes(colina, "Mirador panorámico");

        crearResidenciasNumeradas(todasResidencias, rio, "Paseo del Río", 8);
        crearZonasComunes(rio, "Zona de picnic", "Embarcadero fluvial");

        // =====================  CONTRATOS  =====================

        // Vigentes
        contratoRepository.save(ContratoEntity.builder().urbanizacion(limones)
                .numMinPatrullasSemanales(12).tiempoRespuesta(15).penalizacionEconomica(1500.0)
                .fechaContratacion(hoy.minusMonths(6)).fechaFin(hoy.plusMonths(18)).build());
        contratoRepository.save(ContratoEntity.builder().urbanizacion(mirador)
                .numMinPatrullasSemanales(18).tiempoRespuesta(12).penalizacionEconomica(2200.0)
                .fechaContratacion(hoy.minusMonths(3)).fechaFin(hoy.plusMonths(9)).build());
        contratoRepository.save(ContratoEntity.builder().urbanizacion(sierra)
                .numMinPatrullasSemanales(8).tiempoRespuesta(20).penalizacionEconomica(900.0)
                .fechaContratacion(hoy.minusMonths(12)).fechaFin(hoy.plusMonths(6)).build());
        contratoRepository.save(ContratoEntity.builder().urbanizacion(olivos)
                .numMinPatrullasSemanales(20).tiempoRespuesta(10).penalizacionEconomica(3000.0)
                .fechaContratacion(hoy.minusMonths(1)).fechaFin(hoy.plusMonths(23)).build());
        contratoRepository.save(ContratoEntity.builder().urbanizacion(pinos)
                .numMinPatrullasSemanales(10).tiempoRespuesta(15).penalizacionEconomica(1400.0)
                .fechaContratacion(hoy.minusMonths(4)).fechaFin(hoy.plusMonths(8)).build());
        contratoRepository.save(ContratoEntity.builder().urbanizacion(naranja)
                .numMinPatrullasSemanales(14).tiempoRespuesta(12).penalizacionEconomica(1800.0)
                .fechaContratacion(hoy.minusMonths(2)).fechaFin(hoy.plusMonths(10)).build());
        contratoRepository.save(ContratoEntity.builder().urbanizacion(rio)
                .numMinPatrullasSemanales(9).tiempoRespuesta(18).penalizacionEconomica(1100.0)
                .fechaContratacion(hoy.minusMonths(8)).fechaFin(hoy.plusMonths(4)).build());
        // Futuro
        contratoRepository.save(ContratoEntity.builder().urbanizacion(lago)
                .numMinPatrullasSemanales(10).tiempoRespuesta(18).penalizacionEconomica(1200.0)
                .fechaContratacion(hoy.plusMonths(1)).fechaFin(hoy.plusMonths(13)).build());
        // Caducados
        contratoRepository.save(ContratoEntity.builder().urbanizacion(encinas)
                .numMinPatrullasSemanales(6).tiempoRespuesta(25).penalizacionEconomica(600.0)
                .fechaContratacion(hoy.minusYears(2)).fechaFin(hoy.minusMonths(6)).build());
        contratoRepository.save(ContratoEntity.builder().urbanizacion(colina)
                .numMinPatrullasSemanales(7).tiempoRespuesta(22).penalizacionEconomica(800.0)
                .fechaContratacion(hoy.minusYears(1)).fechaFin(hoy.minusMonths(2)).build());
        // Historial extra
        contratoRepository.save(ContratoEntity.builder().urbanizacion(limones)
                .numMinPatrullasSemanales(10).tiempoRespuesta(20).penalizacionEconomica(1200.0)
                .fechaContratacion(hoy.minusYears(3)).fechaFin(hoy.minusYears(1)).build());

        // =====================  EMPLEADOS (50)  =====================

        String[][] datos = {
            // NIF, Nombre, Apellidos, Teléfono, Domicilio, Tipo
            {"12345678A", "Lucía",     "Gómez García",        "600111222", "Calle Sol 1",          "OPERADOR"},
            {"23456789B", "Carlos",    "Ruiz Fernández",      "600222333", "Calle Luna 2",         "VIGILANTE"},
            {"34567890C", "Marta",     "Díaz López",          "600333444", "Calle Norte 3",        "VIGILANTE"},
            {"45678901D", "Pedro",     "Sanz Martín",         "600444555", "Calle Sur 4",          "JEFE_DE_SEGURIDAD"},
            {"56789012E", "Ana",       "Torres Ruiz",         "600555666", "Calle Este 5",         "VIGILANTE"},
            {"67890123F", "Miguel",    "Navarro Sáez",        "600666777", "Calle Oeste 6",        "VIGILANTE"},
            {"78901234G", "Laura",     "Moreno Blanco",       "600777888", "Calle Arriba 7",       "VIGILANTE"},
            {"89012345H", "David",     "Herrera Castro",      "600888999", "Calle Abajo 8",        "VIGILANTE"},
            {"90123456J", "Elena",     "Jiménez Roca",        "600999000", "Calle Centro 9",       "OPERADOR"},
            {"01234567K", "Sergio",    "Gil Vega",            "601111222", "Plaza Mayor 1",        "VIGILANTE"},
            {"11234567L", "Raquel",    "Peña Soler",          "601222333", "Plaza Mayor 2",        "VIGILANTE"},
            {"21234567M", "Iván",      "Crespo Domínguez",    "601333444", "Plaza Mayor 3",        "JEFE_DE_SEGURIDAD"},
            {"31234567N", "Pablo",     "Ortega Ramos",        "601444555", "Avda. Constitución 1", "VIGILANTE"},
            {"41234567P", "Sandra",    "Vega Iglesias",       "601555666", "Avda. Constitución 2", "VIGILANTE"},
            {"51234567Q", "Álvaro",    "Molina Prieto",       "601666777", "Calle Real 10",        "VIGILANTE"},
            {"61234567R", "Carmen",    "Romero Delgado",      "601777888", "Calle Real 12",        "OPERADOR"},
            {"71234567S", "Javier",    "Santos Calvo",        "601888999", "Calle Libertad 3",     "VIGILANTE"},
            {"81234567T", "Isabel",    "Castillo Nieto",      "602000111", "Calle Libertad 5",     "VIGILANTE"},
            {"91234567U", "Fernando",  "Marín Guerrero",      "602111222", "Calle Paz 1",          "JEFE_DE_SEGURIDAD"},
            {"02345678V", "Teresa",    "León Muñoz",          "602222333", "Calle Paz 3",          "RRHH"},
            {"12345679W", "Diego",     "Giménez Serrano",     "602333444", "Calle Victoria 7",     "VIGILANTE"},
            {"22345679X", "Patricia",  "Rubio Medina",        "602444555", "Calle Victoria 9",     "VIGILANTE"},
            {"32345679Y", "Alberto",   "Suárez Campos",       "602555666", "Paseo de Gracia 2",    "VIGILANTE"},
            {"42345679Z", "Cristina",  "Ortiz Vidal",         "602666777", "Paseo de Gracia 4",    "OPERADOR"},
            {"52345670A", "Marcos",    "Lorenzo Pascual",     "602777888", "Calle Mayor 20",       "VIGILANTE"},
            {"62345670B", "Beatriz",   "Herrero Fuentes",     "602888999", "Calle Mayor 22",       "RRHH"},
            {"72345670C", "Adrián",    "Peña Montero",        "603000111", "Calle Goya 5",         "VIGILANTE"},
            {"82345670D", "Nuria",     "Blanco Aguilar",      "603111222", "Calle Goya 7",         "VIGILANTE"},
            {"92345670E", "Óscar",     "Caballero Cano",      "603222333", "Avda. del Parque 1",   "VIGILANTE"},
            {"03456780F", "Silvia",    "Méndez Ibáñez",       "603333444", "Avda. del Parque 3",   "VIGILANTE"},
            {"13456780G", "Roberto",   "Gallego Flores",      "603444555", "Calle Velázquez 8",    "JEFE_DE_SEGURIDAD"},
            {"23456780H", "Eva",       "Ramos Carmona",       "603555666", "Calle Velázquez 10",   "VIGILANTE"},
            {"33456780I", "Rubén",     "Domínguez Crespo",    "603666777", "Calle Serrano 3",      "VIGILANTE"},
            {"43456780J", "Lorena",    "Pastor Herrera",      "603777888", "Calle Serrano 5",      "OPERADOR"},
            {"53456780K", "Hugo",      "Vargas Soto",         "603888999", "Calle Princesa 11",    "VIGILANTE"},
            {"63456780L", "Andrea",    "Cruz Benítez",        "604000111", "Calle Princesa 13",    "VIGILANTE"},
            {"73456780M", "Víctor",    "Reyes Rojas",         "604111222", "Calle Alcalá 4",       "VIGILANTE"},
            {"83456780N", "Marina",    "Cabrera Santiago",     "604222333", "Calle Alcalá 6",       "RRHH"},
            {"93456780O", "Daniel",    "Ferrer Pardo",        "604333444", "Avda. América 2",      "VIGILANTE"},
            {"04567890P", "Rosa",      "Arias Cortés",        "604444555", "Avda. América 4",      "VIGILANTE"},
            {"14567890Q", "Raúl",      "Guerrero Peña",       "604555666", "Calle Embajadores 1",  "VIGILANTE"},
            {"24567890R", "Gloria",    "Molina Santos",       "604666777", "Calle Embajadores 3",  "OPERADOR"},
            {"34567890S", "Enrique",   "Hidalgo Márquez",     "604777888", "Calle Toledo 7",       "VIGILANTE"},
            {"44567890T", "Pilar",     "Giménez Reyes",       "604888999", "Calle Toledo 9",       "VIGILANTE"},
            {"54567890U", "Alejandro", "Núñez Vera",          "605000111", "Paseo Castellana 15",  "VIGILANTE"},
            {"64567890V", "Inmaculada","Esteban Gil",          "605111222", "Paseo Castellana 17",  "VIGILANTE"},
            {"74567890W", "Francisco", "Ponce Bravo",         "605222333", "Calle Atocha 2",       "VIGILANTE"},
            {"84567890X", "Sara",      "Delgado Mora",        "605333444", "Calle Atocha 4",       "VIGILANTE"},
            {"94567890Y", "Jorge",     "Carrasco Lara",       "605444555", "Calle Montera 1",      "VIGILANTE"},
            {"05678901Z", "Alicia",    "Ramírez Soria",       "605555666", "Calle Montera 3",      "VIGILANTE"},
        };

        List<EmpleadoEntity> empleados = new ArrayList<>();
        for (String[] d : datos) {
            empleados.add(empleadoRepository.save(EmpleadoEntity.builder()
                    .nif(d[0]).nombre(d[1]).apellidos(d[2]).telefono(d[3])
                    .domicilio(d[4]).tipoEmpleado(TipoEmpleado.valueOf(d[5])).build()));
        }

        // =====================  CUENTAS  =====================

        crearCuenta("admin",     "1234", Rol.ROLE_ADMIN,          empleados.get(3));  // Pedro (Jefe)
        crearCuenta("operador",  "1234", Rol.ROLE_OPERADOR,       empleados.get(0));  // Lucía
        crearCuenta("operador2", "1234", Rol.ROLE_OPERADOR,       empleados.get(8));  // Elena
        crearCuenta("operador3", "1234", Rol.ROLE_OPERADOR,       empleados.get(15)); // Carmen
        crearCuenta("jefe",      "1234", Rol.ROLE_JEFE_SEGURIDAD, empleados.get(11)); // Iván
        crearCuenta("jefe2",     "1234", Rol.ROLE_JEFE_SEGURIDAD, empleados.get(18)); // Fernando
        crearCuenta("rrhh",      "1234", Rol.ROLE_RRHH,           empleados.get(19)); // Teresa
        crearCuenta("carlos",    "1234", Rol.ROLE_VIGILANTE,       empleados.get(1));  // Carlos
        crearCuenta("marta",     "1234", Rol.ROLE_VIGILANTE,       empleados.get(2));  // Marta
        crearCuenta("ana",       "1234", Rol.ROLE_VIGILANTE,       empleados.get(4));  // Ana
        crearCuenta("miguel",    "1234", Rol.ROLE_VIGILANTE,       empleados.get(5));  // Miguel
        crearCuenta("laura",     "1234", Rol.ROLE_VIGILANTE,       empleados.get(6));  // Laura

        // =====================  HABILITACIONES  =====================

        String[] categorias = {"Vigilante de seguridad", "Escolta privado",
                "Vigilante de explosivos", "Director de seguridad", "Jefe de seguridad"};

        for (int i = 0; i < empleados.size(); i++) {
            EmpleadoEntity emp = empleados.get(i);
            TipoEmpleado tipo = emp.getTipoEmpleado();
            if (tipo == TipoEmpleado.OPERADOR || tipo == TipoEmpleado.RRHH) continue;

            habilitacionRepository.save(HabilitacionEntity.builder().empleado(emp)
                    .categoriaProfesional(categorias[0])
                    .fechaObtencion(hoy.minusYears(2).plusDays(i * 15L))
                    .fechaCaducidad(hoy.plusYears(3).plusDays(i * 15L)).build());
            if (i % 2 == 0) {
                habilitacionRepository.save(HabilitacionEntity.builder().empleado(emp)
                        .categoriaProfesional(categorias[1])
                        .fechaObtencion(hoy.minusYears(1))
                        .fechaCaducidad(hoy.plusYears(4)).build());
            }
            if (i % 5 == 0) {
                habilitacionRepository.save(HabilitacionEntity.builder().empleado(emp)
                        .categoriaProfesional(categorias[2])
                        .fechaObtencion(hoy.minusYears(3))
                        .fechaCaducidad(hoy.minusMonths(3)).build());
            }
        }

        // =====================  DISPONIBILIDADES  =====================

        // Vacaciones activas
        crearDisponibilidad(empleados.get(2),  TipoDisponibilidad.VACACIONES,   hoy.minusDays(5),  hoy.plusDays(10));
        crearDisponibilidad(empleados.get(9),  TipoDisponibilidad.VACACIONES,   hoy.minusDays(2),  hoy.plusDays(12));
        crearDisponibilidad(empleados.get(20), TipoDisponibilidad.VACACIONES,   hoy.minusDays(1),  hoy.plusDays(6));
        crearDisponibilidad(empleados.get(35), TipoDisponibilidad.VACACIONES,   hoy.minusDays(3),  hoy.plusDays(18));

        // Bajas médicas activas
        crearDisponibilidad(empleados.get(6),  TipoDisponibilidad.BAJA_MEDICA,  hoy.minusDays(15), null);
        crearDisponibilidad(empleados.get(28), TipoDisponibilidad.BAJA_MEDICA,  hoy.minusDays(8),  hoy.plusDays(22));
        crearDisponibilidad(empleados.get(44), TipoDisponibilidad.BAJA_MEDICA,  hoy.minusDays(30), null);

        // Permisos activos
        crearDisponibilidad(empleados.get(13), TipoDisponibilidad.PERMISO,      hoy.minusDays(1),  hoy.plusDays(2));
        crearDisponibilidad(empleados.get(36), TipoDisponibilidad.PERMISO,      hoy,               hoy.plusDays(1));

        // Excedencia
        crearDisponibilidad(empleados.get(46), TipoDisponibilidad.EXCEDENCIA,   hoy.minusMonths(2), null);

        // Baja definitiva
        crearDisponibilidad(empleados.get(49), TipoDisponibilidad.BAJA_DEFINITIVA, hoy.minusMonths(1), null);

        // Vacaciones pasadas (historial)
        crearDisponibilidad(empleados.get(1),  TipoDisponibilidad.VACACIONES,   hoy.minusMonths(3), hoy.minusMonths(3).plusDays(14));
        crearDisponibilidad(empleados.get(4),  TipoDisponibilidad.VACACIONES,   hoy.minusMonths(2), hoy.minusMonths(2).plusDays(10));
        crearDisponibilidad(empleados.get(5),  TipoDisponibilidad.VACACIONES,   hoy.minusMonths(4), hoy.minusMonths(4).plusDays(7));
        crearDisponibilidad(empleados.get(10), TipoDisponibilidad.VACACIONES,   hoy.minusMonths(5), hoy.minusMonths(5).plusDays(21));
        crearDisponibilidad(empleados.get(14), TipoDisponibilidad.BAJA_MEDICA,  hoy.minusMonths(6), hoy.minusMonths(5));

        // =====================  VEHÍCULOS (8)  =====================

        VehiculoEntity coche1 = vehiculoRepository.save(VehiculoEntity.builder()
                .matricula("1234ABC").marca("Dacia").modelo("Duster").build());
        VehiculoEntity coche2 = vehiculoRepository.save(VehiculoEntity.builder()
                .matricula("5678XYZ").marca("Jeep").modelo("Renegade").build());
        VehiculoEntity coche3 = vehiculoRepository.save(VehiculoEntity.builder()
                .matricula("9012DEF").marca("Toyota").modelo("RAV4").build());
        VehiculoEntity coche4 = vehiculoRepository.save(VehiculoEntity.builder()
                .matricula("3456GHI").marca("Seat").modelo("Ateca").build());
        VehiculoEntity coche5 = vehiculoRepository.save(VehiculoEntity.builder()
                .matricula("7890JKL").marca("Hyundai").modelo("Tucson").build());
        VehiculoEntity coche6 = vehiculoRepository.save(VehiculoEntity.builder()
                .matricula("2345MNO").marca("Ford").modelo("Kuga").build());
        VehiculoEntity coche7 = vehiculoRepository.save(VehiculoEntity.builder()
                .matricula("6789PQR").marca("Renault").modelo("Kadjar").build());
        VehiculoEntity coche8 = vehiculoRepository.save(VehiculoEntity.builder()
                .matricula("0123STU").marca("Nissan").modelo("Qashqai").build());

        // =====================  TURNOS Y PATRULLAS  =====================

        TipoTurno[] franjas = {TipoTurno.MADRUGADA, TipoTurno.MANANA, TipoTurno.TARDE, TipoTurno.NOCHE};
        LocalTime[][] horarios = {
                {LocalTime.of(0, 0), LocalTime.of(6, 0)},
                {LocalTime.of(6, 0), LocalTime.of(12, 0)},
                {LocalTime.of(12, 0), LocalTime.of(18, 0)},
                {LocalTime.of(18, 0), LocalTime.MIDNIGHT}
        };

        UrbanizacionEntity[] urbsConContrato = {limones, mirador, sierra, olivos, pinos, naranja, rio};
        VehiculoEntity[] cochesRotacion = {coche1, coche2, coche3, coche4, coche5, coche6, coche7, coche8};

        List<EmpleadoEntity> jefes = empleados.stream()
                .filter(e -> e.getTipoEmpleado() == TipoEmpleado.JEFE_DE_SEGURIDAD).toList();
        List<EmpleadoEntity> vigilantes = empleados.stream()
                .filter(e -> e.getTipoEmpleado() == TipoEmpleado.VIGILANTE).toList();

        List<AlarmaActivaEntity> activacionesParaIncidencias = new ArrayList<>();

        for (int dia = -7; dia <= 0; dia++) {
            LocalDate fecha = hoy.plusDays(dia);

            for (int f = 0; f < 4; f++) {
                TurnoEntity turno = turnoRepository.save(TurnoEntity.builder()
                        .fechaInicio(fecha).horaInicio(horarios[f][0]).horaFin(horarios[f][1])
                        .tipoDeTurno(franjas[f]).build());

                int idx = (Math.abs(dia) + f) % urbsConContrato.length;
                int cocheIdx = (Math.abs(dia) + f) % cochesRotacion.length;
                int jefeIdx = (Math.abs(dia) + f) % jefes.size();
                int vigBase = (Math.abs(dia) * 4 + f) % vigilantes.size();

                PatrullaEntity patrulla = new PatrullaEntity();
                patrulla.setTurno(turno);
                patrulla.setUrbanizacion(urbsConContrato[idx]);
                patrulla.setVehiculo(cochesRotacion[cocheIdx]);
                patrulla.setVigilanteJefe(jefes.get(jefeIdx));
                patrulla.setVigilantes(new ArrayList<>(List.of(
                        vigilantes.get(vigBase),
                        vigilantes.get((vigBase + 1) % vigilantes.size())
                )));
                patrullaRepository.save(patrulla);
            }
        }

        // =====================  ALARMAS  =====================

        List<AlarmaEntity> alarmas = new ArrayList<>();
        TipoAlarma[] tiposAlarma = {TipoAlarma.INTRUSION, TipoAlarma.HUMO, TipoAlarma.SENSOR};
        double latBase = 42.343992, lonBase = -3.696906;

        for (int i = 0; i < Math.min(todasResidencias.size(), 15); i++) {
            alarmas.add(alarmaRepository.save(AlarmaEntity.builder()
                    .zona(todasResidencias.get(i * (todasResidencias.size() / 15)))
                    .tipo(tiposAlarma[i % tiposAlarma.length])
                    .activacionManual(i % 4 == 0)
                    .latitud(latBase + i * 0.001)
                    .longitud(lonBase + i * 0.001).build()));
        }

        alarmaRepository.save(AlarmaEntity.builder()
                .zona(todasResidencias.get(3)).tipo(TipoAlarma.INTRUSION).activacionManual(false)
                .activa(false).latitud(42.344300).longitud(-3.697200).build());

        // =====================  ACTIVACIONES  =====================

        EstadoActivacion[] estadosRotacion = {EstadoActivacion.RESUELTA, EstadoActivacion.FALSA,
                EstadoActivacion.RESUELTA, EstadoActivacion.CONFIRMADA, EstadoActivacion.RESUELTA};

        for (int dia = -14; dia <= -1; dia++) {
            for (int a = 0; a < alarmas.size(); a++) {
                if ((Math.abs(dia) + a) % 3 != 0) continue;

                AlarmaActivaEntity activacion = new AlarmaActivaEntity();
                activacion.setAlarma(alarmas.get(a));
                activacion.setMomento(LocalDateTime.of(hoy.plusDays(dia), LocalTime.of(8 + (a % 12), 30)));
                activacion.setUltimoDisparo(activacion.getMomento());
                activacion.setEstadoActivacion(estadosRotacion[(Math.abs(dia) + a) % estadosRotacion.length]);
                activacionesParaIncidencias.add(alarmaActivaRepository.save(activacion));
            }
        }

        // =====================  INCIDENCIAS  =====================

        TipoIncidencia[] tiposInc = TipoIncidencia.values();
        int incCount = 0;
        for (AlarmaActivaEntity act : activacionesParaIncidencias) {
            if (act.getEstadoActivacion() == EstadoActivacion.RESUELTA && incCount < 20) {
                IncidenciaEntity inc = new IncidenciaEntity();
                inc.setEvento(act);
                inc.setZona(act.getAlarma().getZona());
                inc.setTipo(tiposInc[incCount % tiposInc.length]);
                inc.setDescripcion("Incidencia generada por activación #" + act.getId());
                inc.setAutoAsignada(incCount % 2 == 0);
                if (incCount % 3 != 0) {
                    inc.setMomentoLlegadaLugar(act.getMomento().plusMinutes(12 + incCount));
                }
                incidenciaRepository.save(inc);
                incCount++;
            }
        }

        System.out.println("DataSeeder: " + empleados.size() + " empleados, " +
                todasResidencias.size() + " residencias, " +
                alarmas.size() + " alarmas, " +
                activacionesParaIncidencias.size() + " activaciones, " +
                incCount + " incidencias");
    }

    // ---- Helpers ----

    private UrbanizacionEntity save(String nombre) {
        return urbanizacionRepository.save(UrbanizacionEntity.builder().nombre(nombre).build());
    }

    private void crearResidencias(List<ResidenciaEntity> lista, UrbanizacionEntity urb, String... dirs) {
        for (String dir : dirs) {
            lista.add(residenciaRepository.save(
                    ResidenciaEntity.builder().urbanizacion(urb).direccion(dir).build()));
        }
    }

    private void crearResidenciasNumeradas(List<ResidenciaEntity> lista, UrbanizacionEntity urb, String prefijo, int n) {
        for (int i = 1; i <= n; i++) {
            lista.add(residenciaRepository.save(
                    ResidenciaEntity.builder().urbanizacion(urb).direccion(prefijo + " " + i).build()));
        }
    }

    private void crearZonasComunes(UrbanizacionEntity urb, String... descripciones) {
        for (String desc : descripciones) {
            zonaComunRepository.save(ZonaComunEntity.builder().urbanizacion(urb).descripcion(desc).build());
        }
    }

    private void crearCuenta(String username, String pass, Rol rol, EmpleadoEntity emp) {
        cuentaRepository.save(CuentaEntity.builder()
                .username(username).password(passwordEncoder.encode(pass))
                .authority(rol).cambiarContraseña(false).activa(true).empleado(emp).build());
    }

    private void crearDisponibilidad(EmpleadoEntity emp, TipoDisponibilidad tipo, LocalDate desde, LocalDate hasta) {
        DisponibilidadEntity d = new DisponibilidadEntity();
        d.setTipoDisponibilidad(tipo);
        d.setFechaInicio(desde);
        d.setFechaFin(hasta);
        d.setAprobada(true);
        d.setEmpleado(emp);
        disponibilidadRepository.save(d);
    }
}

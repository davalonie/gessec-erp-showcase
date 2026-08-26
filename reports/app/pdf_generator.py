from datetime import date, datetime
from pathlib import Path
from typing import Any

from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER, TA_LEFT
from reportlab.lib.pagesizes import A4, landscape
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import cm
from reportlab.platypus import (
    PageBreak,
    Paragraph,
    SimpleDocTemplate,
    Spacer,
    Table,
    TableStyle,
)


def _text(value: Any) -> str:
    if value is None:
        return ""

    if isinstance(value, datetime):
        return value.strftime("%d/%m/%Y %H:%M")

    if isinstance(value, date):
        return value.strftime("%d/%m/%Y")

    if isinstance(value, bool):
        return "Sí" if value else "No"

    return str(value)


def _paragraph(value: Any, style: ParagraphStyle) -> Paragraph:
    return Paragraph(_text(value), style)


def _build_table(headers: list[str], rows: list[list[Any]], widths: list[float] | None = None) -> Table:
    styles = getSampleStyleSheet()
    cell_style = ParagraphStyle(
        "Cell",
        parent=styles["Normal"],
        fontSize=7,
        leading=8,
        alignment=TA_LEFT,
    )

    header_style = ParagraphStyle(
        "HeaderCell",
        parent=styles["Normal"],
        fontSize=7,
        leading=8,
        alignment=TA_CENTER,
        textColor=colors.white,
    )

    data = [
        [_paragraph(h, header_style) for h in headers]
    ]

    for row in rows:
        data.append([_paragraph(col, cell_style) for col in row])

    table = Table(data, colWidths=widths, repeatRows=1)

    table.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, 0), colors.HexColor("#333333")),
        ("TEXTCOLOR", (0, 0), (-1, 0), colors.white),
        ("GRID", (0, 0), (-1, -1), 0.25, colors.HexColor("#BBBBBB")),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("FONTNAME", (0, 0), (-1, 0), "Helvetica-Bold"),
        ("FONTSIZE", (0, 0), (-1, -1), 7),
        ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, colors.HexColor("#F4F4F4")]),
        ("LEFTPADDING", (0, 0), (-1, -1), 3),
        ("RIGHTPADDING", (0, 0), (-1, -1), 3),
        ("TOPPADDING", (0, 0), (-1, -1), 3),
        ("BOTTOMPADDING", (0, 0), (-1, -1), 3),
    ]))

    return table


def _add_title(story: list, text: str):
    styles = getSampleStyleSheet()
    title_style = ParagraphStyle(
        "SectionTitle",
        parent=styles["Heading2"],
        fontSize=14,
        leading=18,
        spaceAfter=8,
    )
    story.append(Paragraph(text, title_style))
    story.append(Spacer(1, 0.2 * cm))


def _add_empty_text(story: list, text: str = "No hay datos para este periodo."):
    styles = getSampleStyleSheet()
    story.append(Paragraph(text, styles["Normal"]))
    story.append(Spacer(1, 0.4 * cm))


def generate_weekly_pdf(
    output_path: Path,
    desde: date,
    hasta: date,
    resumen: dict,
    incidencias: list[dict],
    alarmas: list[dict],
    turnos: list[dict],
    kilometraje: list[dict],
) -> Path:
    output_path.parent.mkdir(parents=True, exist_ok=True)

    doc = SimpleDocTemplate(
        str(output_path),
        pagesize=landscape(A4),
        rightMargin=1.2 * cm,
        leftMargin=1.2 * cm,
        topMargin=1.2 * cm,
        bottomMargin=1.2 * cm,
        title=f"Informe semanal GessSec {desde} - {hasta}",
    )

    styles = getSampleStyleSheet()

    title_style = ParagraphStyle(
        "MainTitle",
        parent=styles["Title"],
        fontSize=22,
        leading=26,
        alignment=TA_CENTER,
        spaceAfter=20,
    )

    subtitle_style = ParagraphStyle(
        "Subtitle",
        parent=styles["Normal"],
        fontSize=12,
        leading=16,
        alignment=TA_CENTER,
        spaceAfter=10,
    )

    story = []

    story.append(Paragraph("Informe semanal GessSec", title_style))
    story.append(Paragraph(f"Periodo: {desde.strftime('%d/%m/%Y')} - {hasta.strftime('%d/%m/%Y')}", subtitle_style))
    story.append(Paragraph(f"Generado: {datetime.now().strftime('%d/%m/%Y %H:%M')}", subtitle_style))
    story.append(Spacer(1, 1 * cm))

    _add_title(story, "Resumen ejecutivo")

    resumen_rows = [
        ["Incidencias totales", resumen.get("incidencias_total", 0)],
        ["Incidencias con llegada registrada", resumen.get("incidencias_con_llegada", 0)],
        ["Incidencias sin llegada registrada", resumen.get("incidencias_sin_llegada", 0)],
        ["Incidencias autoasignadas", resumen.get("incidencias_auto_asignadas", 0)],
        ["Alarmas activas/disparos", resumen.get("alarmas_total", 0)],
        ["Alarmas en estado RECIBIDA", resumen.get("alarmas_recibidas", 0)],
        ["Turnos registrados", resumen.get("turnos_total", 0)],
        ["Kilómetros registrados", resumen.get("kilometros_total", 0)],
        ["Actualizaciones de kilometraje", resumen.get("kilometros_actualizaciones", 0)],
    ]

    story.append(_build_table(
        ["Concepto", "Valor"],
        resumen_rows,
        widths=[12 * cm, 5 * cm],
    ))

    story.append(Spacer(1, 0.6 * cm))

    story.append(Paragraph(
        "Nota: las llamadas no se incluyen en el resumen semanal porque la tabla actual de llamadas "
        "no tiene columna de fecha/hora. Para incluirlas semanalmente habría que añadir, por ejemplo, "
        "una columna momento o evento_id.",
        styles["Normal"],
    ))

    story.append(PageBreak())

    _add_title(story, "Incidencias de la semana")

    if incidencias:
        rows = []
        for i in incidencias:
            rows.append([
                i.get("id"),
                i.get("momento"),
                i.get("tipo"),
                i.get("urbanizacion"),
                i.get("zona_comun") or i.get("descripcion_zona") or i.get("zona_id"),
                i.get("descripcion"),
                i.get("auto_asignada"),
                i.get("momento_llegada_lugar"),
                i.get("patrulla_id"),
            ])

        story.append(_build_table(
            [
                "ID",
                "Momento",
                "Tipo",
                "Urbanización",
                "Zona",
                "Descripción",
                "Auto",
                "Llegada",
                "Patrulla",
            ],
            rows,
            widths=[1.2 * cm, 3 * cm, 2.3 * cm, 3 * cm, 3 * cm, 6 * cm, 1.3 * cm, 3 * cm, 1.6 * cm],
        ))
    else:
        _add_empty_text(story)

    story.append(PageBreak())

    _add_title(story, "Alarmas activadas")

    if alarmas:
        rows = []
        for a in alarmas:
            rows.append([
                a.get("id"),
                a.get("ultimo_disparo"),
                a.get("tipo_alarma"),
                a.get("estado_activacion"),
                a.get("urbanizacion"),
                a.get("zona_comun") or a.get("zona_id"),
                a.get("activacion_manual"),
                a.get("latitud"),
                a.get("longitud"),
            ])

        story.append(_build_table(
            [
                "ID",
                "Último disparo",
                "Tipo",
                "Estado",
                "Urbanización",
                "Zona",
                "Manual",
                "Latitud",
                "Longitud",
            ],
            rows,
            widths=[1.2 * cm, 3 * cm, 2.5 * cm, 2.5 * cm, 3 * cm, 3 * cm, 1.5 * cm, 2 * cm, 2 * cm],
        ))
    else:
        _add_empty_text(story)

    story.append(PageBreak())

    _add_title(story, "Turnos y patrullas")

    if turnos:
        rows = []
        for t in turnos:
            jefe = " ".join(filter(None, [t.get("jefe_nombre"), t.get("jefe_apellidos")]))
            vehiculo = " ".join(filter(None, [t.get("marca"), t.get("modelo"), t.get("matricula")]))
            rows.append([
                t.get("id"),
                t.get("fecha_inicio"),
                t.get("hora_inicio"),
                t.get("hora_fin"),
                t.get("tipo_de_turno"),
                t.get("patrulla_id"),
                t.get("urbanizacion"),
                jefe,
                vehiculo,
            ])

        story.append(_build_table(
            [
                "Turno",
                "Fecha",
                "Inicio",
                "Fin",
                "Tipo",
                "Patrulla",
                "Urbanización",
                "Jefe",
                "Vehículo",
            ],
            rows,
            widths=[1.4 * cm, 2.2 * cm, 1.8 * cm, 1.8 * cm, 2.5 * cm, 1.8 * cm, 3.2 * cm, 4 * cm, 4 * cm],
        ))
    else:
        _add_empty_text(story)

    story.append(PageBreak())

    _add_title(story, "Kilometraje")

    if kilometraje:
        rows = []
        for k in kilometraje:
            vehiculo = " ".join(filter(None, [k.get("marca"), k.get("modelo"), k.get("matricula")]))
            rows.append([
                k.get("id"),
                k.get("momento"),
                k.get("turno_id"),
                k.get("patrulla_id"),
                vehiculo,
                k.get("kilometros"),
                k.get("incidencia"),
            ])

        story.append(_build_table(
            [
                "ID",
                "Momento",
                "Turno",
                "Patrulla",
                "Vehículo",
                "Km",
                "Incidencia",
            ],
            rows,
            widths=[1.4 * cm, 3.2 * cm, 2 * cm, 2 * cm, 6 * cm, 2 * cm, 2 * cm],
        ))
    else:
        _add_empty_text(story)

    doc.build(story)
    return output_path

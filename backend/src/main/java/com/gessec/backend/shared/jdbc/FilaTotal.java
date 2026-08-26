package com.gessec.backend.shared.jdbc;

/** Une una proyección JDBC con el COUNT(*) OVER() de su página. */
public record FilaTotal<T>(T contenido, long total) { }

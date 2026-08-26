-- Recupera el notificante de llamadas anteriores cuando el teléfono corresponde
-- de forma inequívoca a un único residente.
UPDATE llamadas l
SET residente_id = coincidencias.residente_id
FROM (
    SELECT regexp_replace(telefono, '[^0-9]', '', 'g') AS telefono_normalizado,
           MIN(id) AS residente_id
    FROM residentes
    GROUP BY regexp_replace(telefono, '[^0-9]', '', 'g')
    HAVING COUNT(*) = 1
) coincidencias
WHERE l.residente_id IS NULL
  AND regexp_replace(l.telefono, '[^0-9]', '', 'g') = coincidencias.telefono_normalizado;

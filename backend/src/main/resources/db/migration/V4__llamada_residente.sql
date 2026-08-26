ALTER TABLE llamadas ADD COLUMN residente_id BIGINT;

ALTER TABLE llamadas
    ADD CONSTRAINT fk_llamadas_residente
    FOREIGN KEY (residente_id) REFERENCES residentes(id);
CREATE INDEX idx_llamadas_residente_id ON llamadas(residente_id);

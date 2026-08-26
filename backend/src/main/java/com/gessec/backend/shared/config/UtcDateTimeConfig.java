package com.gessec.backend.shared.config;

import com.fasterxml.jackson.core.JsonGenerator;
import com.fasterxml.jackson.core.JsonParser;
import com.fasterxml.jackson.databind.DeserializationContext;
import com.fasterxml.jackson.databind.JsonDeserializer;
import com.fasterxml.jackson.databind.JsonSerializer;
import com.fasterxml.jackson.databind.Module;
import com.fasterxml.jackson.databind.SerializerProvider;
import com.fasterxml.jackson.databind.module.SimpleModule;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

import java.io.IOException;
import java.time.LocalDateTime;
import java.time.OffsetDateTime;
import java.time.ZoneOffset;

@Configuration
public class UtcDateTimeConfig {
    @Bean
    Module utcLocalDateTimeModule() {
        SimpleModule module = new SimpleModule("utc-local-date-time");
        module.addSerializer(LocalDateTime.class, new JsonSerializer<>() {
            @Override public void serialize(LocalDateTime value, JsonGenerator gen,
                                            SerializerProvider serializers) throws IOException {
                gen.writeString(value.atOffset(ZoneOffset.UTC).toString());
            }
        });
        module.addDeserializer(LocalDateTime.class, new JsonDeserializer<>() {
            @Override public LocalDateTime deserialize(JsonParser parser,
                                                       DeserializationContext context) throws IOException {
                String value = parser.getValueAsString();
                try {
                    return OffsetDateTime.parse(value).withOffsetSameInstant(ZoneOffset.UTC).toLocalDateTime();
                } catch (RuntimeException ignored) {
                    return LocalDateTime.parse(value);
                }
            }
        });
        return module;
    }
}

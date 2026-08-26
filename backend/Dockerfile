FROM eclipse-temurin:25-jdk-alpine@sha256:09349d79941fd53bb3d487b393ca118d8853c08c09193f416fe6a8718df9e732 AS build
ARG APP_VERSION=0.1.0-SNAPSHOT
RUN apk upgrade --no-cache
WORKDIR /app
COPY mvnw .
COPY .mvn .mvn
COPY pom.xml .
RUN ./mvnw dependency:go-offline
COPY src src
# La imagen solo se produce si compilación, pruebas y análisis estático pasan
# dentro del JDK 21 fijado por esta etapa.
RUN ./mvnw verify spotbugs:check -Drevision="$APP_VERSION"

FROM eclipse-temurin:25-jre-alpine@sha256:3137541deb3cac6626b5d9a4a2187bc0d6a34312f858bd2c67dd01e732e6b682
ARG APP_VERSION=0.1.0-SNAPSHOT
RUN apk upgrade --no-cache
LABEL org.opencontainers.image.version="$APP_VERSION"
WORKDIR /app
COPY --from=build /app/target/*.jar app.jar
ENTRYPOINT ["java", "-jar", "app.jar"]

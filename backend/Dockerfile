FROM eclipse-temurin:21-jdk-alpine@sha256:1ff763083f2993d57d0bf374ab10bb3e2cb873af6c13a04458ebbd3e0337dc76 AS build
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

FROM eclipse-temurin:21-jre-alpine@sha256:3f08b13888f595cc49edabea7250ba69499ba25602b267da591720769400e08c
ARG APP_VERSION=0.1.0-SNAPSHOT
RUN apk upgrade --no-cache
LABEL org.opencontainers.image.version="$APP_VERSION"
WORKDIR /app
COPY --from=build /app/target/*.jar app.jar
ENTRYPOINT ["java", "-jar", "app.jar"]

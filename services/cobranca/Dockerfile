FROM eclipse-temurin:25.0.5_8-jdk-noble AS jdk
WORKDIR /src
# o pom e o wrapper primeiro: as dependências ficam em cache enquanto o pom não muda
COPY .mvn .mvn
COPY mvnw pom.xml ./
RUN ./mvnw -q dependency:go-offline
COPY src src
RUN ./mvnw -q package -DskipTests

FROM eclipse-temurin:25.0.5_8-jre-noble AS jre
# UID 1001: é o dono da chave em /certs/cobranca/servidor.key
RUN useradd --system --uid 1001 cobranca
WORKDIR /app
COPY --from=jdk /src/target/cobranca-*.jar app.jar
USER cobranca
ENTRYPOINT ["java", "-jar", "app.jar"]

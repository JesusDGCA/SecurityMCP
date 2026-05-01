# ESTADIO 1: Compilacion y Publicacion
# Usamos el SDK de .NET 9 para compilar el codigo
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copiar el archivo de proyecto y restaurar dependencias
# Se asume que el Dockerfile esta en la raiz de la solucion
COPY ["SecurityMCP.Server.csproj", "./"]
RUN dotnet restore "SecurityMCP.Server.csproj"

# Copiar todo el codigo fuente y publicar los binarios
COPY . .
RUN dotnet publish "SecurityMCP.Server.csproj" -c Release -o /app/publish

# ESTADIO 2: Entorno de Ejecucion con Herramientas de Seguridad
# Usamos la imagen de runtime mas ligera para la ejecucion final
FROM mcr.microsoft.com/dotnet/runtime:9.0 AS final
WORKDIR /app

# Instalar dependencias del sistema (Java para OWASP, Python para Semgrep y ZAP)
RUN apt-get update && apt-get install -y \
    python3 \
    python3-pip \
    openjdk-17-jre \
    wget \
    unzip \
    curl \
    && rm -rf /var/lib/apt/lists/*

# 1. Instalar Semgrep (Para SAST e IAST)
RUN pip3 install semgrep --break-system-packages

# 2. Instalar OWASP Dependency-Check (Para SCA)
RUN wget https://github.com/jeremylong/DependencyCheck/releases/download/v9.0.9/dependency-check-9.0.9-release.zip \
    && unzip dependency-check-9.0.9-release.zip -d /opt/ \
    && ln -s /opt/dependency-check/bin/dependency-check.sh /usr/bin/dependency-check \
    && rm dependency-check-9.0.9-release.zip

# 3. Instalar OWASP ZAP (Para DAST - Script de Baseline) usando curl como alternativa
RUN curl -L https://raw.githubusercontent.com/zaproxy/zaproxy/main/docker/zap-baseline.py -o /usr/bin/zap-baseline.py \
    && chmod +x /usr/bin/zap-baseline.py

# COPIAR LOS BINARIOS
COPY --from=build /app/publish .

# Crear directorios necesarios para el funcionamiento del orquestrador
RUN mkdir -p /code /code/proof /app/proof

# Establecer permisos
RUN chmod -R 777 /code

# El punto de entrada ejecuta tu servidor MCP
ENTRYPOINT ["dotnet", "SecurityMCP.Server.dll"]
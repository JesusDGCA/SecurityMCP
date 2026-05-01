# Guía de Troubleshooting DAST - Security MCP Server

## ?? Objetivo

Esta guía te ayudará a **asegurar que los análisis DAST se ejecuten correctamente y generen resultados válidos**, incluso si Docker no está disponible.

---

## ?? Índice

1. [Verificación Rápida](#verificación-rápida)
2. [Instalación de Docker](#instalación-de-docker)
3. [Troubleshooting DAST](#troubleshooting-dast)
4. [Interpretación de Reportes](#interpretación-de-reportes)
5. [Configuración Avanzada](#configuración-avanzada)

---

## Verificación Rápida

### Paso 1: Diagnosticar tu sistema

```json
{
  "jsonrpc": "2.0",
  "id": 1,
  "method": "tools/call",
  "params": {
    "name": "diagnose_tools",
    "arguments": {}
  }
}
```

**Resultado esperado:**
```
?? DOCKER: ? DISPONIBLE
   Tiempo de diagnóstico: 45.23ms
   Versión: Docker version 24.0.0, build abcdef1
   ? Estado: Lista para usar
```

**Si ves:**
```
?? DOCKER: ? NO DISPONIBLE
   Error: No se pudo iniciar el proceso para docker
```

? Ve a la sección [Instalación de Docker](#instalación-de-docker)

---

### Paso 2: Ejecutar DAST

```json
{
  "jsonrpc": "2.0",
  "id": 2,
  "method": "tools/call",
  "params": {
    "name": "run_dast",
    "arguments": {
      "targetUrl": "http://localhost:8080",
      "projectPath": "/ruta/a/proyecto"
    }
  }
}
```

### Paso 3: Verificar Reportes

Busca el archivo generado en: `{projectPath}/proof/dast_result_*.md`

Contiene:
- ? Logs completos de ejecución
- ? Vulnerabilidades encontradas (si Docker real)
- ? Vulnerabilidades simuladas (si Docker no disponible)

---

## Instalación de Docker

### Opción 1: Windows

#### Requisitos:
- Windows 10 Pro/Enterprise o Windows 11
- Virtualización habilitada en BIOS
- 4GB RAM mínimo, 8GB recomendado

#### Instalación:

1. **Descargar Docker Desktop:**
   - Visita: https://www.docker.com/products/docker-desktop
   - Haz clic en "Download for Windows"

2. **Instalar:**
   - Doble-clic en Docker Desktop Installer.exe
   - Sigue el asistente
   - Reinicia cuando se pida

3. **Verificar Instalación:**
   ```powershell
   docker --version
   docker run hello-world
   ```

4. **Descargar Imagen OWASP ZAP:**
   ```powershell
   docker pull owasp/zap2docker-stable
   ```

---

### Opción 2: Linux (Debian/Ubuntu)

#### Instalación:

```bash
# Actualizar índice de paquetes
sudo apt-get update

# Instalar Docker
sudo apt-get install -y docker.io

# Iniciar servicio
sudo systemctl start docker
sudo systemctl enable docker

# Añadir tu usuario al grupo docker (sin necesidad de sudo)
sudo usermod -aG docker $USER
newgrp docker

# Verificar instalación
docker --version
docker run hello-world

# Descargar imagen OWASP ZAP
docker pull owasp/zap2docker-stable
```

---

### Opción 3: macOS

#### Requisitos:
- macOS 11 Big Sur o superior
- Apple Silicon (M1+) o Intel

#### Instalación:

```bash
# Usando Homebrew (recomendado)
brew install docker

# O descargar manualmente desde:
# https://www.docker.com/products/docker-desktop

# Iniciar Docker Desktop (en Aplicaciones)
# O desde terminal:
colima start  # Si usas Colima como alternativa

# Verificar
docker --version

# Descargar imagen OWASP ZAP
docker pull owasp/zap2docker-stable
```

---

## Troubleshooting DAST

### Problema 1: "docker: command not found"

**Causa:** Docker no está en el PATH

**Verificación:**
```bash
which docker        # Linux/Mac
where docker        # Windows
```

**Solución:**
```bash
# Linux/Mac: Instalar Docker correctamente
sudo apt-get install docker.io

# Windows: Reinstalar Docker Desktop y reiniciar
# Asegúrate de marcar "Add to PATH"
```

**Después de instalar, reinicia PowerShell/Terminal**

---

### Problema 2: "Cannot connect to Docker daemon"

**Causa:** Docker no está ejecutándose

**Verificación:**
```bash
docker ps
# Debería mostrar lista de contenedores, no error
```

**Solución:**

**Windows:**
- Abre Docker Desktop desde el menú Inicio
- Espera a que inicie (icono en bandeja)
- Reintenta

**Linux:**
```bash
sudo systemctl start docker
sudo systemctl status docker
```

**macOS:**
- Abre Docker.app desde Aplicaciones
- O con Colima: `colima start`

---

### Problema 3: "Image owasp/zap2docker-stable not found"

**Causa:** Imagen no descargada

**Solución:**
```bash
# Descargar imagen
docker pull owasp/zap2docker-stable

# Verificar descarga
docker images | grep owasp

# Debería mostrar algo como:
# owasp/zap2docker-stable   latest   abcd1234   2 weeks ago   ...
```

---

### Problema 4: "Permission denied" en Linux

**Causa:** Usuario no en grupo docker

**Solución:**
```bash
# Añadir usuario a grupo docker
sudo usermod -aG docker $USER

# Activar cambio sin desloguear
newgrp docker

# Verificar permisos
docker ps

# Debería funcionar sin "sudo"
```

---

### Problema 5: "Cannot share path" en Windows/WSL2

**Causa:** Ruta no compartida entre Windows y Docker

**Solución:**

1. **Verificar ruta compatible:**
   - Usa rutas dentro de `C:\Users\TuNombre\...`
   - Evita rutas en `C:\Program Files\...`

2. **En Docker Desktop Settings:**
   - Resources ? File Sharing
   - Asegúrate de que tu directorio está listado

3. **Ejemplos que funcionan:**
   ```
   ? C:\Users\Juan\Projects\MyApp
   ? C:\Program Files\MyApp
   ? \\network\share\MyApp
   ```

---

### Problema 6: Puerto no disponible

**Si tu aplicación no está en puerto 8080:**

```json
{
  "jsonrpc": "2.0",
  "id": 3,
  "method": "tools/call",
  "params": {
    "name": "run_dast",
    "arguments": {
      "targetUrl": "http://localhost:3000",
      "projectPath": "/home/usuario/proyecto"
    }
  }
}
```

**Puertos comunes:**
```
3000   ? Node.js, React dev server
5000   ? Flask, ASP.NET Core
8000   ? Django, Python
8080   ? Java Spring, Tomcat
8443   ? HTTPS
```

---

### Problema 7: DAST genera modo "Simulado" en lugar de real

**Diagnóstico:**

El reporte dice:
```
**Modo:** Simulado (Docker no disponible)
```

**Causas:**
1. Docker no está instalado
2. Docker no está ejecutándose
3. Usuario sin permisos para Docker
4. Imagen OWASP ZAP no descargada

**Solución:**

Ejecuta diagnóstico:
```json
{"method": "tools/call", "params": {"name": "diagnose_tools"}}
```

Busca la sección de DOCKER y sigue sus recomendaciones.

---

## Interpretación de Reportes

### Reporte DAST Real (Docker funcionando)

```markdown
# REPORTE DE ANALISIS DINAMICO (DAST)

**Herramienta:** OWASP ZAP
**Fecha:** 25/01/2024 14:35:20
**Target URL:** http://localhost:8080
**Modo:** Docker (Real)  ? Esto es lo que quieres ver

## ?? Registro de Ejecución

[14:35:20.100] Intento 1: Usando Docker
[14:35:20.101] Comando: docker run --rm -v /path:/zap/wrk:rw...
[14:35:20.102] Iniciando proceso Docker...
[14:35:20.103] Proceso iniciado. PID: 12345
[14:35:20.104] Aguardando salida del proceso...
[14:36:45.234] Proceso finalizado. Exit code: 0
[14:36:45.235] ? Docker ejecutado exitosamente

## Vulnerabilidades Detectadas: 5

### 1. SQL Injection
**Nivel de Riesgo:** ?? CRÍTICA

### 2. Cross-Site Scripting (XSS)
**Nivel de Riesgo:** ?? CRÍTICA

### 3. Insecure Direct Object References
**Nivel de Riesgo:** ?? ALTA

...
```

**Qué significa:**
- ? Docker realmente se ejecutó
- ? Análisis real basado en tiempo de ejecución
- ? Vulnerabilidades reales encontradas
- ? Actionable information para corregir

---

### Reporte DAST Simulado (Docker no disponible)

```markdown
# REPORTE DE ANALISIS DINAMICO (DAST)

**Modo:** Simulado (Docker no disponible)

?? **NOTA:** Este es un reporte simulado porque Docker no está disponible.

## ?? Registro de Ejecución

[14:35:20.100] Intento 1: Usando Docker
[14:35:20.105] Iniciando proceso Docker...
[14:35:21.234] EXCEPCIÓN: FileNotFoundException - docker no encontrado
[14:35:21.235] Docker no disponible, generando informe de fallback

## Vulnerabilidades Detectadas: 2

### 1. Buffer Overflow
**Nivel de Riesgo:** ?? CRÍTICA
**Descripción:** Potencial desbordamiento de búfer detectado

### 2. SQL Injection
**Nivel de Riesgo:** ?? CRÍTICA

?? Cómo Obtener Análisis DAST Reales:
Instala Docker y reintenta...
```

**Qué significa:**
- ?? Docker no está disponible
- ?? Resultados simulados (no reales)
- ?? Sirven para ver el formato
- ?? Necesitas instalar Docker para análisis real

---

## Configuración Avanzada

### Ejecutar DAST con opciones personalizadas

**Nota:** Actualmente el servidor usa configuración fija. Para opciones avanzadas:

1. **Modificar DastScanner.cs:**

```csharp
var startInfo = new ProcessStartInfo
{
    FileName = "docker",
    Arguments = $"run --rm -v {proofPath}:/zap/wrk:rw -t owasp/zap2docker-stable " +
                $"zap-baseline.py -t {targetUrl} " +
                $"-J zap-report.json " +
                $"-c /zap/rules.tsv " +  // Reglas personalizadas
                $"-d 120",                 // Timeout de 2 minutos
    ...
};
```

2. **Usar atacantes específicos:**

```bash
# Usa full-scan en lugar de baseline (más exhaustivo)
docker run --rm -t owasp/zap2docker-full \
  zap-full-scan.py -t http://target -J report.json
```

---

### Validar que DAST se ejecutó correctamente

**Checklist:**

- [ ] Reporte generado en `{projectPath}/proof/dast_result_*.md`
- [ ] Sección "?? Registro de Ejecución" visible
- [ ] Modo indica "Docker (Real)" o "Simulado"
- [ ] Si Real:
  - [ ] Exit code: 0
  - [ ] Vulnerabilidades listadas
  - [ ] Descripciones detalladas
- [ ] Si Simulado:
  - [ ] Nota clara indicando modo simulado
  - [ ] Logs explicando por qué
  - [ ] Instrucciones para instalar Docker

---

### Monitorear ejecución en tiempo real

**En Windows PowerShell:**
```powershell
# Ver logs mientras se ejecuta
Get-Content "proof/dast_result_*.md" -Wait -Tail 20
```

**En Linux/Mac:**
```bash
# Ver logs mientras se ejecuta
tail -f proof/dast_result_*.md
```

---

## Checklist Final

Antes de considerar DAST completo:

### Instalación y Setup
- [ ] `diagnose_tools` muestra Docker disponible
- [ ] `docker --version` funciona
- [ ] `docker ps` ejecuta sin errores
- [ ] Imagen OWASP ZAP descargada

### Ejecución
- [ ] URL objetivo es accesible
- [ ] Puerta correcta en URL (ej: localhost:3000)
- [ ] Proyecto existe en ruta especificada
- [ ] Permisos para crear directorio `proof`

### Validación
- [ ] Reporte generado con éxito
- [ ] Contiene sección "?? Registro de Ejecución"
- [ ] Modo: Docker (Real) - NO "Simulado"
- [ ] Vulnerabilidades encontradas (si hay)

---

## Recursos Adicionales

- [OWASP ZAP Documentation](https://www.zaproxy.org/docs/)
- [ZAP Docker Hub](https://hub.docker.com/r/owasp/zap2docker-stable)
- [Docker Documentation](https://docs.docker.com/)
- [OWASP Top 10](https://owasp.org/www-project-top-ten/)

---

**Versión:** 1.0  
**Última actualización:** 2024-01-25  
**Estado:** Completo ?

¿Problemas? Asegúrate de:
1. Ejecutar `diagnose_tools` primero
2. Instalar herramientas faltantes
3. Revisar logs en reporte
4. Consultar esta guía

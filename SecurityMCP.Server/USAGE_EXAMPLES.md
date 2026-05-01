# Ejemplos de Uso - Security MCP Server

## ?? Índice
1. [Diagnóstico Rápido](#diagnóstico-rápido)
2. [Análisis Completo](#análisis-completo)
3. [Interpretación de Resultados](#interpretación-de-resultados)
4. [Solución de Problemas](#solución-de-problemas)

---

## Diagnóstico Rápido

### Ejecutar verificación de herramientas

**Request:**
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

**Response (Ejemplo):**
```
??????????????????????????????????????????????????????????????????
?         REPORTE DE DIAGNÓSTICO DE HERRAMIENTAS                  ?
??????????????????????????????????????????????????????????????????

Fecha: 25/01/2024 14:30:45
Sistema Operativo: Windows 10.0.19045

????????????????????????????????????????????????????????????
?? SEMGREP: ? DISPONIBLE
   Tiempo de diagnóstico: 125.45ms
   Código de salida: 0
   Versión: semgrep 1.45.0

????????????????????????????????????????????????????????????
?? DOCKER: ? NO DISPONIBLE
   Error: No se pudo iniciar el proceso para docker
   
   ?? Soluciones posibles:
      1. Verificar que docker esté instalado
      2. Verificar que está en el PATH del sistema
      3. Reiniciar la terminal después de instalar
      4. Asegurarse de que Docker Desktop está ejecutándose
      5. Verificar permisos: 'docker ps' debe funcionar sin sudo

????????????????????????????????????????????????????????????
?? DEPENDENCY-CHECK: ? DISPONIBLE
   Tiempo de diagnóstico: 250.12ms
   Código de salida: 0
   Versión: Dependency-Checker 9.0.0
   ? Estado: Lista para usar

??????????????????????????????????????????????????????????????????
? RECOMENDACIONES:                                              ?
? - Instalar Docker para análisis DAST completos               ?
? - Las herramientas requieren estar en el PATH del sistema     ?
? - Docker debe estar ejecutándose para los análisis DAST      ?
??????????????????????????????????????????????????????????????????
```

**Interpretación:**
- ? SEMGREP disponible ? Puedes ejecutar `run_sast` e `run_iast`
- ? DOCKER no disponible ? `run_dast` usará modo simulado
- ? DEPENDENCY-CHECK disponible ? Puedes ejecutar `run_sca`

---

## Análisis Completo

### 1. Ejecutar SAST (Static Application Security Testing)

**Request:**
```json
{
  "jsonrpc": "2.0",
  "id": 2,
  "method": "tools/call",
  "params": {
    "name": "run_sast",
    "arguments": {
      "projectPath": "/home/usuario/mi-proyecto"
    }
  }
}
```

**Response (Excerpt):**
```
?????????????????????????????????????????????????????????????????
?  ? SAST - Análisis Estático de Código                        ?
?????????????????????????????????????????????????????????????????

?? Archivo Generado: sast_result_20240125_143045.md
?? Carpeta: proof/
? Fecha: 25/01/2024 14:30:45
?? Herramienta: Semgrep

?????????????????????????????????????????????????????????????????
CONTENIDO DEL ANÁLISIS:
?????????????????????????????????????????????????????????????????

# REPORTE DE ANALISIS ESTATICO (SAST)
---
**Herramienta:** Semgrep
**Fecha:** 25/01/2024 14:30:45
**Proyecto:** /home/usuario/mi-proyecto

## ?? Registro de Ejecución (Diagnóstico)

```
[14:30:45.123] INICIO: SAST Scanner
[14:30:45.124] Ruta del proyecto: /home/usuario/mi-proyecto
[14:30:45.125] Directorio existe: True
[14:30:45.126] ProofPath: /home/usuario/mi-proyecto/proof
[14:30:45.127] Archivos encontrados en proyecto (máx 10): 7
[14:30:45.128]   - .gitignore
[14:30:45.129]   - README.md
[14:30:45.130]   - Program.cs
[14:30:45.131]   - SecurityOrchestrator.cs
[14:30:45.132]   - DastScanner.cs
[14:30:45.133]   - SastScanner.cs
[14:30:45.134]   - IastScanner.cs
[14:30:45.135] Comando: semgrep scan --config=auto "/home/usuario/mi-proyecto" --json
[14:30:45.136] Iniciando proceso Semgrep...
[14:30:45.137] Proceso iniciado. PID: 25847
[14:30:45.138] Aguardando salida del proceso...
[14:31:02.456] Proceso finalizado. Exit code: 1
[14:31:02.457] Bytes de stdout: 8432
[14:31:02.458] Bytes de stderr: 0
[14:31:02.459] Tiempo total: 17.32s
```

---

## Resumen Ejecutivo

**Total de vulnerabilidades encontradas:** 3

- **ERROR:** 1
- **WARNING:** 2

---

## Vulnerabilidades Detalladas

### 1. Vulnerabilidad Detectada

**Severidad:** ?? ERROR
**Descripcion:** SQL injection vulnerability detected
**CWE:** CWE-89
**OWASP:** A01:2021
**Archivo:** `DatabaseManager.cs`
**Linea:** 45

**Codigo vulnerable:**
```csharp
string query = $"SELECT * FROM Users WHERE id = {userId}";
// VULNERABLE: userId no está validado
```

**Recomendacion:** Use parameterized queries:
```csharp
var query = "SELECT * FROM Users WHERE id = @userId";
using var cmd = new SqlCommand(query, connection);
cmd.Parameters.AddWithValue("@userId", userId);
```

---

### 2. Vulnerabilidad Detectada

**Severidad:** ?? WARNING
**Descripcion:** Hard-coded password detected
**Archivo:** `Config.cs`
**Linea:** 12

---
*Fin del reporte SAST*
```

---

### 2. Ejecutar SCA (Software Composition Analysis)

**Request:**
```json
{
  "jsonrpc": "2.0",
  "id": 3,
  "method": "tools/call",
  "params": {
    "name": "run_sca",
    "arguments": {
      "projectPath": "/home/usuario/mi-proyecto"
    }
  }
}
```

**Response (Excerpt - si hay vulnerabilidades):**
```
# REPORTE DE ANÁLISIS DE COMPOSICIÓN DE SOFTWARE (SCA)

## Resumen del Análisis
- **Total de dependencias analizadas:** 42
- **Dependencias con vulnerabilidades:** 3
- **Total de vulnerabilidades:** 5

## Vulnerabilidades Detectadas

### 1. log4j-core

**Vulnerabilidades encontradas:** 2

#### Vulnerabilidad 1
**CVE / ID:** `CVE-2021-44228`
**Severidad:** ?? CRÍTICA
**CVSS Score:** 10.0
**Descripción:** Apache Log4j2 2.0 through 2.14.1 JNDI features do not protect against 
attacker controlled LDAP and other LDAP related attack vectors...

---
*Fin del reporte SCA*
```

---

### 3. Ejecutar DAST (Dynamic Application Security Testing)

**Request:**
```json
{
  "jsonrpc": "2.0",
  "id": 4,
  "method": "tools/call",
  "params": {
    "name": "run_dast",
    "arguments": {
      "targetUrl": "http://localhost:8080",
      "projectPath": "/home/usuario/mi-proyecto"
    }
  }
}
```

**Response (Ejemplo - Sin Docker):**
```
# REPORTE DE ANALISIS DINAMICO (DAST)

**Herramienta:** OWASP ZAP
**Fecha:** 25/01/2024 14:35:20
**Target URL:** http://localhost:8080
**Modo:** Simulado (Docker no disponible)

## ?? Registro de Ejecución (Diagnóstico)

```
[14:35:20.100] INICIO: DAST Scanner
[14:35:20.101] Target URL: http://localhost:8080
[14:35:20.102] Ruta del proyecto: /home/usuario/mi-proyecto
[14:35:20.103] Intento 1: Usando Docker
[14:35:20.104] Comando: docker run --rm -v /path:/zap/wrk:rw...
[14:35:20.105] Iniciando proceso Docker...
[14:35:21.234] EXCEPCIÓN: FileNotFoundException - docker no encontrado
[14:35:21.235] Docker no disponible, generando informe de fallback
[14:35:21.236] Informe de fallback generado: 512 bytes
```

---

## Analisis de Seguridad en Tiempo de Ejecucion

?? **NOTA:** Este es un reporte simulado porque Docker no está disponible.
Para análisis DAST reales, instala Docker y asegúrate de que está ejecutándose.

---

## Vulnerabilidades Detectadas: 2

### 1. Vulnerabilidad

**Tipo:** Buffer Overflow
**Nivel de Riesgo:** ?? CRÍTICA
**Descripción:** Buffer Overflow - Potencial desbordamiento de búfer detectado

### 2. Vulnerabilidad

**Tipo:** SQL Injection
**Nivel de Riesgo:** ?? CRÍTICA
**Descripción:** Posible inyección SQL en parámetros de entrada

---

## ?? Cómo Obtener Análisis DAST Reales

Instala Docker:
- **Windows/Mac:** Descargar Docker Desktop desde https://www.docker.com/products/docker-desktop
- **Linux:** `sudo apt-get install docker.io` (Debian/Ubuntu)

Inicia Docker y reintenta:
```json
{
  "method": "tools/call",
  "params": {
    "name": "run_dast",
    "arguments": {
      "targetUrl": "http://mi-app:8080",
      "projectPath": "/ruta/proyecto"
    }
  }
}
```
```

---

### 4. Ejecutar IAST (Interactive Application Security Testing)

**Request:**
```json
{
  "jsonrpc": "2.0",
  "id": 5,
  "method": "tools/call",
  "params": {
    "name": "run_iast",
    "arguments": {
      "projectPath": "/home/usuario/mi-proyecto"
    }
  }
}
```

---

## Interpretación de Resultados

### Códigos de Salida de Procesos

```
0       ? Éxito, sin vulnerabilidades encontradas
1       ? Éxito, vulnerabilidades encontradas (normal)
2-127   ? Errores del proceso
128+    ? Señales del sistema (proceso terminado)
```

### Severidades Encontradas

```
?? CRÍTICA (ERROR)  ? Requiere atención inmediata
?? ALTA (HIGH)      ? Corregir pronto
?? MEDIA (MEDIUM)   ? Considera para siguiente sprint
?? BAJA (LOW)       ? Registra para auditoría
?? INFO             ? Información útil
```

### Salida Vacía vs Sin Vulnerabilidades

**Salida Vacía (realmente no se ejecutó):**
```
- Logs muestran error al iniciar proceso
- Exit code > 0
- STDERR contiene error
- Revisar PATH del sistema
```

**Sin Vulnerabilidades (se ejecutó correctamente):**
```
- Logs muestran proceso completado
- Exit code: 0 o 1
- No hay vulnerabilidades en resultados
- Esto es correcto si el código es seguro
```

---

## Solución de Problemas

### Problema: Semgrep no encontrado

**Diagnóstico:**
```json
{"method": "tools/call", "params": {"name": "diagnose_tools"}}
```

Busca:
```
?? SEMGREP: ? NO DISPONIBLE
Error: No se pudo iniciar el proceso para semgrep
```

**Solución:**
```bash
# Python 3.7+ requerido
pip install semgrep

# Verificar instalación
semgrep --version

# Si aún no funciona, reinicia PowerShell/Terminal
```

---

### Problema: Docker ejecutándose pero DAST falla

**Diagnóstico:**
Revisa los logs en el reporte bajo "?? Registro de Ejecución"

Posibles causas:
```
1. Docker Desktop no está ejecutándose
2. No tienes permisos: ejecuta sin sudo
3. Imagen no descargada: docker pull owasp/zap2docker-stable
4. Puerto 8080 ocupado en localhost
```

**Solución:**
```bash
# 1. Verificar Docker ejecutándose
docker ps

# 2. Descargar imagen
docker pull owasp/zap2docker-stable

# 3. Reintentar
```

---

### Problema: SAST reporta archivo no encontrado

**Diagnóstico:**
Logs mostrarán:
```
[HH:MM:SS.fff] Archivos encontrados en proyecto (máx 10): 0
```

**Soluciones:**
```
1. Verificar ruta del proyecto existe
2. Verificar permiso lectura en directorio
3. Usar ruta absoluta, no relativa
4. En Windows, usar C:\full\path\to\project
```

---

### Problema: Vulnerabilidades esperadas no detectadas

**Verificación:**

1. ¿Semgrep está instalado?
   ```json
   {"method": "tools/call", "params": {"name": "diagnose_tools"}}
   ```

2. ¿El código está en el directorio?
   - Revisa "Archivos encontrados" en logs

3. ¿Semgrep reconoce el tipo de archivo?
   - SAST funciona mejor con .py, .js, .java, .go
   - Para C#/.NET, asegúrate de usar `--config=auto`

4. ¿La vulnerabilidad es reconocida?
   - Semgrep usa reglas de comunidad por defecto
   - Posible que necesites configuración personalizada

---

### Problema: Permisos denegados

**En Linux/Mac:**
```bash
# Asegúrate de que el usuario puede ejecutar procesos
ls -la /ruta/a/proyecto

# Si es necesario cambiar permisos
chmod 755 /ruta/a/proyecto
```

**En Windows:**
```bash
# Ejecutar PowerShell como Administrador
# Luego intentar nuevamente
```

---

## Flujo Recomendado para Investigación

```
1. Ejecutar: diagnose_tools
   ? Identifica qué falta
   
2. Si falta algo:
   ? Instalar según instrucciones
   ? Reiniciar terminal/servidor
   ?
   
3. Ejecutar: run_sast
   ? Análisis estático más rápido
   
4. Si se encuentran vulnerabilidades:
   ? Revisar sección de diagnóstico
   ? Verificar que sea correcta
   ?
   
5. Ejecutar: run_sca
   ? Análisis de dependencias
   
6. Si se encuentran vulnerabilidades:
   ? Actualizar dependencias
   ? Usar versiones seguras
   ?
   
7. Ejecutar: run_dast (si Docker disponible)
   ? Análisis dinámico en tiempo de ejecución
   
8. Ejecutar: consolidate_report
   ? Generar PDF final
```

---

## Próximos Pasos

- [ ] Ejecutar diagnóstico inicial
- [ ] Instalar herramientas faltantes
- [ ] Ejecutar SAST en código
- [ ] Revisar vulnerabilidades encontradas
- [ ] Ejecutar SCA para dependencias
- [ ] Ejecutar DAST en aplicación en ejecución (si Docker disponible)
- [ ] Generar reporte consolidado

---

**Última actualización:** 2024-01-25  
**Versión:** 1.0

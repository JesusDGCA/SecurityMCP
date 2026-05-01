# ?? INICIO RÁPIDO - 3 Minutos

## Paso 1: Compilar (30 segundos)

```bash
cd C:\Users\Jezuz\OneDrive\Escritorio\SecurityMCP\SecurityMCP.Server
dotnet build
```

**Resultado esperado:**
```
? Compilación realizado correctamente
```

---

## Paso 2: Diagnosticar tu Sistema (1 minuto)

**Enviar esta solicitud al servidor:**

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
?? SEMGREP: ? DISPONIBLE
   Versión: semgrep X.X.X

?? DOCKER: ? NO DISPONIBLE
   Error: No se pudo iniciar el proceso para docker
   
   ?? Soluciones posibles:
      1. Verificar que docker esté instalado
      2. Asegurarse de que Docker Desktop está ejecutándose
      3. Descargar desde: https://www.docker.com/products/docker-desktop

?? DEPENDENCY-CHECK: ? DISPONIBLE
   Versión: Dependency-Checker X.X.X
```

**Si algo no está disponible:** Instálalo siguiendo las instrucciones.

---

## Paso 3: Ejecutar tu Primer Análisis (1.5 minutos)

**Enviar esta solicitud:**

```json
{
  "jsonrpc": "2.0",
  "id": 2,
  "method": "tools/call",
  "params": {
    "name": "run_sast",
    "arguments": {
      "projectPath": "C:\\Users\\Jezuz\\OneDrive\\Escritorio\\SecurityMCP\\SecurityMCP.Server"
    }
  }
}
```

**Resultado esperado:**
- Análisis completado
- Reporte generado en: `C:\...\SecurityMCP.Server\proof\sast_result_*.md`

**Para ver el reporte:**
```bash
# En PowerShell
cat proof\sast_result_*.md
```

---

## ? Listo!

Ahora tienes:

? Sistema diagnosticado  
? Herramientas verificadas  
? Primer análisis completado  
? Reporte con logs completos  

---

## ?? Si Hay Problemas

1. **"diagnose_tools" falla:**
   - Verifica que el servidor está ejecutándose
   - Verifica la sintaxis JSON

2. **Herramienta no disponible:**
   - Sigue las instrucciones del diagnóstico
   - Instala la herramienta faltante
   - Reinicia el servidor

3. **SAST no detecta vulnerabilidades:**
   - Busca la sección "?? Registro de Ejecución" en el reporte
   - Verifica qué comando se ejecutó
   - Verifica el exit code
   - Lee cualquier error capturado

4. **"Docker no disponible":**
   - No es problema para SAST/SCA/IAST
   - Para DAST real, instala Docker (ver diagnostics)
   - Mientras tanto, DAST funciona en modo simulado

---

## ?? Para Aprender Más

Abre estos archivos en este orden:

1. `README_MEJORAS.md` - Guía rápida
2. `USAGE_EXAMPLES.md` - Ejemplos con respuestas
3. `DAST_TROUBLESHOOTING.md` - Si hay problemas
4. `IMPROVEMENTS_SUMMARY.md` - Cambios detallados
5. `TECHNICAL_SUMMARY.md` - Detalles técnicos

---

## ?? Checklist

- [ ] Compilé el proyecto
- [ ] Ejecuté diagnose_tools
- [ ] Vi qué herramientas tengo
- [ ] Ejecuté run_sast
- [ ] Revisé el reporte generado
- [ ] Leí la sección de diagnóstico

---

**¡Listo para usar!** ??

Cualquier duda, consulta la documentación o revisa los logs en los reportes.

<#
Descarga y reduce el catálogo de alimentos USDA FoodData Central SR Legacy (abril 2018, dominio público).

Origen:
  Página: https://fdc.nal.usda.gov/download-datasets (sección "SR Legacy", formato JSON)
  Archivo: https://fdc.nal.usda.gov/fdc-datasets/FoodData_Central_sr_legacy_food_json_2018-04.zip (~13 MB zip, ~210 MB JSON)

Nutrientes extraídos (por 100 g):
  208 = calorías (kcal) — se omiten alimentos sin calorías
  203 = proteína (g) — ausente vale 0
  205 = carbohidratos (g) — ausente vale 0
  204 = grasas (g) — ausente vale 0

Salida:
  FitTrack.Negocio/Alimentos/Datos/alimentos-usda-sr-legacy.json
#>

$ErrorActionPreference = "Stop"

$url = "https://fdc.nal.usda.gov/fdc-datasets/FoodData_Central_sr_legacy_food_json_2018-04.zip"
$rutaZip = Join-Path $env:TEMP "sr_legacy.zip"
$carpetaExtraida = Join-Path $env:TEMP "sr_legacy"
$raizRepo = Split-Path -Parent $PSScriptRoot
$rutaSalida = Join-Path $raizRepo "FitTrack.Negocio\Alimentos\Datos\alimentos-usda-sr-legacy.json"

if (-not (Get-Command python -ErrorAction SilentlyContinue)) {
    throw "Se requiere Python instalado para procesar el JSON de USDA (~210 MB)."
}

if (-not (Test-Path $rutaZip)) {
    Write-Host "Descargando catálogo SR Legacy desde $url ..."
    Invoke-WebRequest -Uri $url -OutFile $rutaZip -UseBasicParsing
}

Write-Host "Descomprimiendo en $carpetaExtraida ..."
Expand-Archive -Path $rutaZip -DestinationPath $carpetaExtraida -Force

$jsonOriginal = Get-ChildItem -Path $carpetaExtraida -Filter "*.json" | Select-Object -First 1 -ExpandProperty FullName
if (-not $jsonOriginal) {
    throw "No se encontró el archivo JSON dentro de $carpetaExtraida."
}

$carpetaSalida = Split-Path -Parent $rutaSalida
if (-not (Test-Path $carpetaSalida)) {
    New-Item -ItemType Directory -Path $carpetaSalida -Force | Out-Null
}

$codigoPython = @'
import json
import sys

origen, destino = sys.argv[1], sys.argv[2]

with open(origen, "r", encoding="utf-8") as f:
    datos = json.load(f)

alimentos = []
for item in datos.get("SRLegacyFoods", []):
    nombre = (item.get("description") or "").strip()
    if not nombre:
        continue

    nutrientes = {}
    for n in item.get("foodNutrients", []):
        numero = n.get("nutrient", {}).get("number")
        cantidad = n.get("amount")
        if numero in ("208", "203", "205", "204") and cantidad is not None:
            nutrientes[numero] = cantidad

    if "208" not in nutrientes or nutrientes["208"] <= 0:
        continue

    alimentos.append({
        "nombre": nombre,
        "calorias": round(float(nutrientes["208"]), 2),
        "proteina": round(float(nutrientes.get("203", 0.0)), 2),
        "carbohidratos": round(float(nutrientes.get("205", 0.0)), 2),
        "grasas": round(float(nutrientes.get("204", 0.0)), 2),
    })

with open(destino, "w", encoding="utf-8", newline="\n") as f:
    json.dump(alimentos, f, ensure_ascii=False, separators=(",", ":"))

print(f"Alimentos generados: {len(alimentos)}")
'@

Write-Host "Generando JSON compacto en $rutaSalida ..."
$codigoPython | python - $jsonOriginal $rutaSalida
if ($LASTEXITCODE -ne 0) {
    throw "Error al procesar el catálogo con Python."
}

$archivo = Get-Item $rutaSalida
Write-Host ("Archivo listo: {0} ({1:N0} bytes)" -f $archivo.FullName, $archivo.Length)

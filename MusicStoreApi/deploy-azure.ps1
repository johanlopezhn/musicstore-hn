param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[a-z0-9-]{3,40}$')]
    [string]$AppName,

    [Parameter(Mandatory = $true)]
    [string]$SmtpHost,

    [Parameter(Mandatory = $true)]
    [string]$SmtpUser,

    [Parameter(Mandatory = $true)]
    [string]$SmtpPassword,

    [Parameter(Mandatory = $true)]
    [string]$SmtpFrom,

    [string]$SmtpPort = "587",
    [ValidateSet("true", "false")]
    [string]$SmtpEnableSsl = "true",

    [string]$ResourceGroup = "rg-musicstore-hn",
    [string]$Location = "eastus2",
    [string]$PlanName = "plan-musicstore-hn",
    [ValidateSet("F1", "B1", "S1")]
    [string]$Sku = "B1",
    [string]$SubscriptionId
)

$ErrorActionPreference = "Stop"

function Assert-Command([string]$name) {
    if (-not (Get-Command $name -ErrorAction SilentlyContinue)) {
        throw "No se encontro '$name'. Instala Azure CLI con: winget install -e --id Microsoft.AzureCLI"
    }
}

Assert-Command az
Assert-Command dotnet

if ($SubscriptionId) {
    az account set --subscription $SubscriptionId --only-show-errors
    if ($LASTEXITCODE -ne 0) { throw "No se pudo seleccionar la suscripcion $SubscriptionId" }
}

$accountJson = az account show --only-show-errors -o json 2>$null
if (-not $accountJson) { throw "No hay sesion de Azure. Ejecuta: az login" }
$account = $accountJson | ConvertFrom-Json
Write-Host "Suscripcion: $($account.name) [$($account.id)]"
Write-Host "Usuario: $($account.user.name)"

$runtimes = az webapp list-runtimes --os linux --only-show-errors -o tsv
if (-not ($runtimes -match 'DOTNETCORE\|10\.0')) {
    throw "El stack DOTNETCORE|10.0 no esta disponible en este entorno."
}

Write-Host "Creando/verificando recursos en $Location..." -ForegroundColor Cyan

$rgExists = az group show --name $ResourceGroup --query name -o tsv --only-show-errors 2>$null
if (-not $rgExists) {
    az group create --name $ResourceGroup --location $Location --only-show-errors -o none
    if ($LASTEXITCODE -ne 0) { throw "No se pudo crear el resource group" }
}

$planExists = az appservice plan show --name $PlanName --resource-group $ResourceGroup --query name -o tsv --only-show-errors 2>$null
if (-not $planExists) {
    az appservice plan create --name $PlanName --resource-group $ResourceGroup --sku $Sku --is-linux --only-show-errors -o none
    if ($LASTEXITCODE -ne 0) { throw "No se pudo crear el App Service Plan ($Sku)" }
} else {
    az appservice plan update --name $PlanName --resource-group $ResourceGroup --sku $Sku --only-show-errors -o none
}

$webAppExists = az webapp show --name $AppName --resource-group $ResourceGroup --query name -o tsv --only-show-errors 2>$null
if (-not $webAppExists) {
    az webapp create --name $AppName --resource-group $ResourceGroup --plan $PlanName --runtime "DOTNETCORE:10.0" --only-show-errors -o none
    if ($LASTEXITCODE -ne 0) { throw "No se pudo crear el Web App" }
} else {
    az webapp config set --name $AppName --resource-group $ResourceGroup --linux-fx-version "DOTNETCORE|10.0" --only-show-errors -o none
}

Write-Host "Generando llave JWT y configurando App Settings..." -ForegroundColor Cyan
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 64
$rng.GetBytes($bytes)
$rng.Dispose()
$jwtKey = [Convert]::ToBase64String($bytes)

$settings = @(
    "ASPNETCORE_ENVIRONMENT=Production",
    "ASPNETCORE_URLS=http://0.0.0.0:8080",
    "WEBSITES_PORT=8080",
    "WEBSITES_ENABLE_APP_SERVICE_STORAGE=true",
    "SCM_DO_BUILD_DURING_DEPLOYMENT=false",
    "ConnectionStrings__Default=Data Source=/home/musicstore.db",
    "Storage__Root=/home/uploads",
    "Jwt__Key=$jwtKey",
    "Jwt__Issuer=MusicStoreHN",
    "Jwt__Audience=MusicStoreApp",
    "Jwt__AccessMinutes=30",
    "Email__Host=$SmtpHost",
    "Email__Port=$SmtpPort",
    "Email__EnableSsl=$SmtpEnableSsl",
    "Email__User=$SmtpUser",
    "Email__Password=$SmtpPassword",
    "Email__From=$SmtpFrom",
    "Email__DisplayName=Music Store HN"
)
az webapp config appsettings set --name $AppName --resource-group $ResourceGroup --settings @settings --only-show-errors -o none
if ($LASTEXITCODE -ne 0) { throw "No se pudieron configurar los App Settings" }

az webapp config set --name $AppName --resource-group $ResourceGroup --startup-file "dotnet MusicStore.Api.dll" --linux-fx-version "DOTNETCORE|10.0" --min-tls-version "1.2" --ftps-state "Disabled" --only-show-errors -o none
az webapp update --name $AppName --resource-group $ResourceGroup --https-only true --only-show-errors -o none
if ($Sku -ne "F1") {
    az webapp config set --name $AppName --resource-group $ResourceGroup --always-on true --only-show-errors -o none
}

Write-Host "Publicando en Release..." -ForegroundColor Cyan
$project = Join-Path $PSScriptRoot "src\MusicStore.Api\MusicStore.Api.csproj"
$publish = Join-Path $env:TEMP "musicstore-azure-publish"
$zip = Join-Path $env:TEMP "musicstore-azure-publish.zip"
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
if (Test-Path $zip) { Remove-Item $zip -Force }

dotnet publish $project -c Release -o $publish --nologo -p:UseAppHost=false
if ($LASTEXITCODE -ne 0) { throw "Fallo dotnet publish" }

Compress-Archive -Path (Join-Path $publish "*") -DestinationPath $zip -Force

Write-Host "Desplegando ZIP..." -ForegroundColor Cyan
az webapp deploy --name $AppName --resource-group $ResourceGroup --src-path $zip --type zip --clean true --only-show-errors -o none
if ($LASTEXITCODE -ne 0) { throw "Fallo el despliegue ZIP" }

$url = "https://$AppName.azurewebsites.net"
Write-Host ""
Write-Host "Listo. URL: $url" -ForegroundColor Green
Write-Host "Swagger: $url/swagger"
Write-Host "Health:  $url/health"
Write-Host ""

Write-Host "Esperando a que arranque..."
$online = $false
for ($i = 0; $i -lt 30; $i++) {
    try {
        $response = Invoke-WebRequest "$url/health" -UseBasicParsing -TimeoutSec 10
        if ($response.StatusCode -eq 200) {
            Write-Host "API en linea: $($response.Content)" -ForegroundColor Green
            $online = $true
            break
        }
    } catch {
        Start-Sleep -Seconds 5
    }
}

if (-not $online) {
    Write-Host "La API aun no responde. Revisa los logs en el portal (Log stream) o ejecuta:" -ForegroundColor Yellow
    Write-Host "  az webapp log tail --name $AppName --resource-group $ResourceGroup"
}

Write-Host ""
Write-Host "Push: agrega Firebase__CredentialsJson en Configuration > Application settings con el JSON de la cuenta de servicio."
Write-Host "Siguiente paso: cambiar musicstoreBaseUrl en gradle.properties y baseUrl en Postman a $url/"

# Wedding Planner

Plantilla monolítica para planificar eventos con .NET 10, ASP.NET Core MVC y vistas Razor. La aplicación web contiene la interfaz, autenticación y acceso a datos en el mismo proceso. No incluye Angular ni un proyecto de API.

## Estructura

```text
src/
  Core/            Entidades y reglas de dominio
  Application/     Casos de uso, DTOs y contratos
  Infrastructure/  DbContext, Identity y persistencia EF Core
  Web/             Aplicación ASP.NET Core MVC + Razor
tests/
  Unit/            Pruebas unitarias de casos de uso y lógica de aplicación
```

## Contexto rápido para nuevas sesiones

Usa este archivo como punto de partida y consulta después solo los archivos de la parte que vayas a cambiar. Es un mapa del proyecto, no sustituye al código actual: verifica la implementación relevante antes de editar.

- `src/Web/Program.cs`: composición de dependencias y arranque HTTP; aplica las migraciones al iniciar.
- `src/Web/Controllers/`, `Views/` y `Configuration/`: interfaz MVC/Razor y configuración web.
- `src/Application/UseCases/`: handlers de casos de uso; `Abstractions/` define contratos y `Implementations/` contiene servicios de aplicación.
- `src/Core/Domain/`: entidades y enums del dominio.
- `src/Infrastructure/Data/`: `ApplicationDbContext` y migraciones EF Core.
- `src/Application/DependencyInjection.cs` y `src/Infrastructure/DependencyInjection.cs`: registro de servicios de cada capa.
- `tests/Unit/`: pruebas unitarias.

### Flujo y límites entre capas

`Web` compone y presenta; `Application` coordina casos de uso y contratos; `Core` contiene el dominio; `Infrastructure` implementa persistencia y servicios externos.

Mantén las dependencias apuntando hacia el dominio y la aplicación. Los casos de uso no deben depender de EF Core ni de ASP.NET Core. La persistencia utiliza EF Core con PostgreSQL y la autenticación local utiliza ASP.NET Core Identity.

Al retomar trabajo, revisa el estado actual del repositorio antes de modificar archivos y conserva los cambios locales existentes.

## Requisitos

- .NET SDK 10.0.0 o una versión compatible según `global.json`.
- Docker Desktop con Docker Compose.
- Copiar `.env.example` a `.env` y completar los valores necesarios.
- PostgreSQL accesible desde la aplicación.

El archivo `.env` real no debe versionarse.

## Ejecutar con Docker

Docker Compose administra exclusivamente los siguientes servicios:

- `web`: aplicación ASP.NET Core.
- `rustfs`: almacenamiento de archivos compatible con S3.
- `clamav`: análisis antivirus de documentos.

**PostgreSQL es un contenedor independiente y preexistente.** Este Compose no lo crea, modifica, conecta directamente a sus redes, detiene ni elimina, y tampoco administra su volumen.

Docker Compose crea automáticamente una red predeterminada para los servicios del proyecto. No se necesitan declaraciones de redes personalizadas para que Web, RustFS y ClamAV se comuniquen.

La comunicación interna utiliza los nombres de los servicios:

- Web accede a RustFS mediante `http://rustfs:9000`.
- Web accede a ClamAV mediante `clamav:3310`.

RustFS y ClamAV no publican puertos al host en la configuración principal.

### Configuración de PostgreSQL

Configura en `.env`:

```dotenv
DB_HOST=
DB_PORT=5432
DB_NAME=
DB_USER=
DB_PASSWORD=
```

`DB_HOST` debe ser accesible desde el contenedor Web. No utilices `localhost` ni `127.0.0.1`, ya que apuntarían al propio contenedor.

Para esta configuración, utiliza una IP privada del VPS accesible desde Docker y el puerto publicado por el contenedor PostgreSQL.

Ten en cuenta:

- PostgreSQL debe estar escuchando en una interfaz accesible desde el contenedor Web.
- El puerto debe estar publicado o ser accesible mediante una ruta de red válida.
- Las reglas de firewall deben permitir únicamente los orígenes autorizados.
- No expongas PostgreSQL a Internet.
- No modifiques ni recrees el contenedor PostgreSQL como parte de este despliegue.

Si el puerto publicado en el host es diferente del puerto interno de PostgreSQL, utiliza el puerto accesible desde Web.

### Despliegue

Una vez configurado `.env`:

```bash
docker compose config
docker compose up -d --build
```

Para verificar los servicios:

```bash
docker compose ps
docker compose logs --tail 100 web
docker compose logs --tail 100 rustfs
docker compose logs --tail 100 clamav
```

La aplicación queda disponible en el puerto configurado mediante `WEB_PORT`, cuyo valor predeterminado es `8080`.

Web aplica las migraciones al iniciar. Antes de desplegar, verifica que la conexión apunte a la base correcta y realiza una copia de seguridad.

PostgreSQL no está incluido en `depends_on`. Si no está disponible, Web puede fallar durante el inicio.

**Precauciones durante el despliegue:**

- Conserva el mismo nombre de proyecto Compose para reutilizar los volúmenes existentes.
- No elimines volúmenes antiguos automáticamente.
- No utilices `docker compose down -v`.
- Evita `--remove-orphans` sin identificar previamente los contenedores afectados.
- No ejecutes comandos que detengan o eliminen el PostgreSQL preexistente.

## Ejecutar sin Docker

Requiere PostgreSQL accesible desde la máquina y un archivo `.env` en la raíz del repositorio.

```powershell
if (-not (Test-Path .env)) { Copy-Item .env.example .env }
dotnet run --project src/Web
```

Para crear migraciones manualmente:

```powershell
dotnet tool install --global dotnet-ef
cd src/Web
dotnet ef migrations add InitialCreate
dotnet ef database update
```

Las cuentas locales actuales utilizan ASP.NET Core Identity con cookies.

## Autenticación externa

La configuración utiliza `Authentication:Provider`, con valores `None`, `Firebase` o `Supabase`.

Los valores se inyectan desde `.env` mediante Docker y están enlazados a `ExternalAuthenticationOptions`.

La validación de tokens y el alta de usuarios se implementarán detrás de esta configuración cuando se elija el proveedor definitivo. No se guardan claves privadas ni tokens en el repositorio.

## Documentos y RustFS

Los archivos nuevos utilizan:

- `IFileStorageService` en Application.
- `S3FileStorageService` en Infrastructure.
- AWS SDK for .NET para la comunicación S3.
- PostgreSQL para guardar metadatos y claves de almacenamiento.

Los archivos binarios no se guardan en PostgreSQL.

Los enlaces `FileUrl` anteriores siguen funcionando como enlaces externos, con el mismo acceso previo. No se importan ni se protegen automáticamente.

Los archivos nuevos requieren una contratación del proveedor en la boda y una sesión Identity cuyo ID coincida con `Wedding.CoordinatorId`.

Actualmente la interfaz no asigna coordinadores: una boda sin coordinador no puede recibir archivos hasta que un administrador asigne uno mediante un procedimiento externo autorizado.

### Configuración de RustFS

En `.env` configura:

```dotenv
RUSTFS_ACCESS_KEY=
RUSTFS_SECRET_KEY=
RUSTFS_BUCKET=wedding-documents
RUSTFS_REGION=us-east-1
```

Utiliza credenciales únicas y seguras. No publiques `.env` ni utilices credenciales de ejemplo conocidas.

El servicio RustFS utiliza:

- Endpoint interno: `http://rustfs:9000`.
- Consola interna: puerto `9001`.
- Volumen persistente: `rustfs_data`.
- Bucket privado.

Los puertos de RustFS no se publican al host en el Compose principal.

Si necesitas acceder temporalmente a la consola desde el host, agrega de forma temporal una publicación limitada a localhost en el servicio RustFS:

```yaml
ports:
  - "127.0.0.1:9000:9000"
  - "127.0.0.1:9001:9001"
```

Después de aplicar el cambio, puedes acceder a la consola desde `http://localhost:9001`.

En un VPS remoto utiliza un túnel SSH para acceder a localhost. No publiques estos puertos en interfaces públicas.

Una vez finalizada la administración, elimina las publicaciones temporales y recrea el servicio:

```bash
docker compose up -d rustfs
```

La recreación conserva los datos del volumen `rustfs_data`.

Crea el bucket privado desde la consola o mediante AWS CLI. Por ejemplo:

```bash
aws s3 mb s3://wedding-documents --endpoint-url http://localhost:9000
```

Configura previamente las credenciales y la región correspondientes.

Para ejecutar Web fuera de Docker, configura `FileStorage__Endpoint`, `FileStorage__Bucket`, `FileStorage__Region`, `FileStorage__AccessKey`, `FileStorage__SecretKey`, `FileStorage__UseSSL` y `FileStorage__ForcePathStyle`.

Utiliza HTTPS fuera de desarrollo. El bucket debe permanecer privado.

### Validación de archivos

`FileStorage:MaxFileSizeBytes` limita cada archivo a 10 MiB por defecto y debe estar entre 1 y 10 485 760 bytes.

En la creación de documentos:

- Kestrel limita la solicitud completa a 11 MiB para contemplar el overhead multiparte.
- Cada sección admite hasta 10 MiB.
- Solo se acepta un archivo.
- El servicio mantiene su propia validación.

Las solicitudes excesivas pueden recibir HTTP 413, HTTP 400 o un cierre de conexión, según el momento en que se detecte el exceso.

`FileStorage:AllowedExtensions` permite restringir PDF, JPG y PNG.

El servidor comprueba nombre, extensión, MIME y estructura:

- PDF: cabecera, `startxref` y terminador.
- PNG: chunks IHDR, IDAT e IEND.
- JPEG: marcadores, dimensiones y segmentos de imagen.

Estas comprobaciones no equivalen a una decodificación completa ni garantizan la integridad semántica de los archivos.

El selector del navegador es solo una ayuda. Ampliar la lista de formatos requiere implementar también la validación correspondiente.

## Antivirus ClamAV

Cada carga de archivo pasa primero las validaciones de formato y después por `IFileSecurityScanner`.

Infrastructure implementa el protocolo `INSTREAM` de ClamAV con lectura por bloques, timeout y cancelación.

Solo un resultado inequívoco `Clean` permite subir el archivo a RustFS y registrar sus metadatos.

La política es fail closed:

- Archivo infectado: se rechaza.
- Error de comunicación: se rechaza.
- Timeout: se rechaza.
- Respuesta desconocida: se rechaza.
- Antivirus no disponible: se rechaza.

Los archivos rechazados no se almacenan en el bucket definitivo.

Los documentos externos anteriores mantienen su comportamiento y no quedan protegidos automáticamente por esta integración.

### Análisis de descargas

Como los objetos anteriores no tienen una marca verificable de análisis, las descargas protegidas también se analizan antes de entregarse.

Se copia el objeto a un archivo temporal privado, se analiza esa misma copia y se elimina al completar la operación o ante un error.

Si ClamAV no está disponible o rechaza el contenido, tampoco se entrega la descarga.

El directorio temporal debe disponer de espacio suficiente y permisos privados. Esta verificación añade latencia y uso de disco.

### Configuración de ClamAV

El servicio utiliza la imagen:

```text
clamav/clamav:1.5
```

Configuración:

- Puerto interno: `3310`.
- Volumen persistente de firmas: `clamav_data`.
- Actualizaciones mediante FreshClam.
- Comprobación de actualizaciones: 12 veces al día.
- Alertas para documentos cifrados y límites de análisis excedidos.
- Sin publicación del puerto al host.

Web utiliza:

```text
Antivirus__Host=clamav
Antivirus__Port=3310
Antivirus__Enabled=true
Antivirus__Required=true
```

El servicio Web espera a que ClamAV alcance el estado saludable antes de iniciar.

El healthcheck utiliza `clamdcheck.sh` y el primer inicio puede demorar varios minutos mientras se preparan las firmas.

El estado saludable indica que ClamAV está listo para analizar; no garantiza por sí solo que las firmas estén actualizadas. Supervisa los logs y las actualizaciones.

Para diagnosticar el servicio:

```bash
docker compose ps clamav
docker compose exec clamav clamdcheck.sh
docker compose logs --tail 100 clamav
```

El límite de memoria configurado para ClamAV en Compose es de 1 GiB. Supervisa el consumo real del VPS y los posibles eventos OOM. Ajusta este límite según las mediciones y la concurrencia esperada.

### Opciones de antivirus

Las opciones `Antivirus:Enabled` y `Antivirus:Required` deben permanecer en `true`.

Configura:

- `Antivirus:Host`
- `Antivirus:Port`
- `Antivirus:TimeoutSeconds`: entre 1 y 300 segundos; predeterminado 30.
- `Antivirus:MaxScanSizeBytes`: entre 1 y 10 485 760 bytes; predeterminado 10 MiB.

Si el límite de análisis es menor que el límite de subida, los archivos que lo superen se rechazan.

Mantén `StreamMaxLength` de ClamAV igual o superior al límite configurado para la aplicación.

Para ejecutar Web fuera de Docker se necesita un ClamAV accesible por una red privada y los valores correspondientes de `Antivirus__Host` y `Antivirus__Port`.

El protocolo TCP de ClamAV no cifra ni autentica. No lo expongas a Internet ni a redes no confiables.

### Prueba de integración EICAR

Existe una prueba opcional para comprobar la detección mediante un ClamAV real aislado.

```powershell
docker run -d --rm --name wp-clamav-integration -p 127.0.0.1::3310 --memory 4g -e CLAMAV_NO_FRESHCLAMD=true -e CLAMD_CONF_AlertExceedsMax=yes -e CLAMD_CONF_AlertEncryptedDoc=yes clamav/clamav:1.5

docker inspect --format '{{.State.Health.Status}}' wp-clamav-integration

docker port wp-clamav-integration 3310

$env:CLAMAV_TEST_PORT = '<puerto-local-asignado>'

dotnet test tests\Unit\WeddingPlanner.Tests.Unit.csproj --filter 'FullyQualifiedName~Real_clamav_detects_eicar'

docker stop wp-clamav-integration

Remove-Item Env:\CLAMAV_TEST_PORT
```

Espera a que el estado sea `healthy` antes de ejecutar la prueba.

EICAR es un archivo de prueba inofensivo diseñado para verificar la detección antivirus. No se almacena en RustFS.

La prueba aislada no sustituye la supervisión de FreshClam en el servicio normal.

## Seguridad y mantenimiento de documentos

Las descargas pasan por el servidor y se entregan como adjuntos sin URL pública.

`DocumentAuthorization:RequireCoordinatorAuthorization` controla la autorización por coordinador para cargas, descargas, eliminaciones y listados. Es `true` por defecto. Aun desactivada, se comprueban el proveedor, la contratación y la existencia de la boda. En Compose se configura mediante `DOCUMENT_REQUIRE_COORDINATOR_AUTHORIZATION` (por defecto `true`); `.env.example` la desactiva explícitamente para desarrollo.

Los archivos `appsettings.json` y `appsettings.Development.json` son locales y están ignorados por Git. La sección versionada en `src/Web/appsettings.example.json` muestra el valor seguro; para trabajar sin usuarios fuera de Compose, añade la misma sección a `appsettings.Development.json` con `RequireCoordinatorAuthorization` en `false`, o configura `DocumentAuthorization__RequireCoordinatorAuthorization=false` en el entorno de desarrollo.

La aplicación rechaza el inicio con esta opción desactivada fuera de Development. No expongas Development públicamente: sin autorización por coordinador cualquier visitante puede acceder a los documentos. Antes de un despliegue público, implementa autenticación y asignación de coordinadores, utiliza un entorno distinto de Development y configura la opción en `true`.

El stream y la respuesta S3 se liberan al completar o fallar la copia temporal, antes del análisis y la entrega.

Los listados filtran en PostgreSQL por proveedor, asignación y boda, y por coordinador cuando corresponde, sin seguimiento EF ni consultas por documento.

Si falla el registro después de subir, se intenta borrar el objeto. Si la compensación falla, se registra la clave para su limpieza manual.

La eliminación primero marca el documento como pendiente en la base de datos. Si falla S3, vuelve a pulsar Eliminar para reintentar.

No se puede borrar un proveedor con documentos vinculados: elimina primero sus documentos.

La migración `AddVendorDocumentStorage` conserva los enlaces existentes y no admite reversión automática porque descartaría referencias a objetos. Realiza una copia de seguridad antes de aplicarla.

En producción:

- Utiliza HTTPS.
- Usa credenciales secretas y permisos mínimos.
- Mantén el bucket privado.
- Configura el proxy inverso para aceptar al menos 11 MiB en la ruta de carga.
- Establece límites y tiempos de espera adecuados en el proxy.
- Supervisa errores de almacenamiento y documentos pendientes de eliminación.

## Validación

```powershell
docker compose config
dotnet build WeddingPlanner.slnx
dotnet test WeddingPlanner.slnx
```

La validación de Compose debe realizarse con un `.env` correctamente configurado.

## Decisiones de esta plantilla

- `Web` es el único ejecutable y no publica controladores API.
- `Core` contiene el modelo de negocio y no conoce ninguna capa externa.
- `Application` contiene casos de uso y contratos; no conoce EF Core ni ASP.NET Core.
- `Infrastructure` implementa los contratos de persistencia.
- `Web` compone las dependencias y consume casos de uso.
- Identity se integra en el monolito mediante `AddDefaultIdentity` y Razor Pages.
- PostgreSQL se administra por separado y Web accede mediante una IP privada del VPS.
- RustFS y ClamAV se administran en el Compose de la aplicación.

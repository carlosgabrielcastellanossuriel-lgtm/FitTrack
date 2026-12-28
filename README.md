## FitTrack

**FitTrack** es un gestor de calorías y macronutrientes diseñado para brindar un control claro y preciso sobre la alimentación diaria. El sistema evalúa y calcula metas calóricas y de macronutrientes (proteínas, carbohidratos y grasas) personalizadas a partir de los datos del perfil del usuario (peso, altura, edad, sexo, nivel de actividad y objetivo nutricional: déficit, superávit o mantenimiento).

A través de un catálogo interactivo de alimentos —que integra opciones predeterminadas e ítems personalizados—, FitTrack permite registrar las porciones consumidas durante el día. El sistema consolida los datos en tiempo real, alerta mediante notificaciones cuando se supera el tope diario y ofrece un panel de control para consultar el consumo actual y el historial.

---

## Entidades Principales
* **Usuario:** Representa la cuenta de acceso: correo, contraseña (almacenada como hash), rol y estado de la cuenta.
* **PerfilUsuario:** Almacena los datos antropométricos y de estilo de vida del usuario (edad, peso, altura, sexo y nivel de actividad), su objetivo nutricional y las metas calculadas de calorías y macronutrientes.
* **Alimento:** Catálogo de insumos nutricionales (básicos y personalizados) con sus valores de calorías, proteínas, carbohidratos y grasas.
* **RegistroComida:** Asocia un alimento y su porción consumida al día en curso, calculando los valores nutricionales aportados.
* **ResumenDiario:** Acumula el consumo diario del usuario y gestiona el estado del día (*En Progreso, Dentro de Meta, Excedido, Cerrado*).

---

## Tecnologías Utilizadas
* **Lenguaje:** C#
* **Framework:** .NET 10 | ASP.NET Core
* **Acceso a Datos (ORM):** Entity Framework Core 10
* **Base de Datos:** Microsoft SQL Server
* **Hash de contraseñas:** BCrypt.Net-Next
* **Documentación de la API:** Swagger UI
* **Envío de correos:** SMTP (`System.Net.Mail`)

## Estructura de la solución

| Proyecto | Tipo | Responsabilidad |
|---|---|---|
| `FitTrack.Api` | ASP.NET Core Web API | Controladores, atributos de seguridad (`[RequiereSesion]`, `[RequiereRol]`) y arranque de la aplicación. |
| `FitTrack.Core` | Biblioteca | Capa transversal: usuarios, sesiones, contraseñas, cola de correos, `ContextoBD` y migraciones. |
| `FitTrack.Negocio` | Biblioteca | Lógica del dominio nutricional: perfil, cálculo de metas y resumen diario con su máquina de estados. |
| `FitTrack.Enviador` | Aplicación de consola | Lee los correos pendientes de la cola y los envía por SMTP. |
| `FitTrack.Web` | Aplicación web (React + Vite) | Interfaz de usuario construida con Tailwind CSS v4, React Router y Recharts. |

Dependencias: `Api` → `Core` y `Negocio`; `Negocio` → `Core`; `Enviador` → `Core`; `Web` consume `Api` por HTTP. `Core` no depende de ningún otro proyecto.

## Prerrequisitos

* [.NET SDK 10](https://dotnet.microsoft.com/download)
* [Node.js](https://nodejs.org/) LTS (para ejecutar el frontend `FitTrack.Web`)
* Microsoft SQL Server (o SQL Server Express / LocalDB)
* Herramienta de migraciones de EF Core: `dotnet tool install --global dotnet-ef`
* Una cuenta SMTP (por ejemplo, Gmail con contraseña de aplicación) si quieres que se envíen los correos de activación y recuperación

### Pasos de Instalación

1. **Clonar el repositorio:**

```bash
git clone https://github.com/carlosgabrielcastellanossuriel-lgtm/FitTrack.git
cd FitTrack
```

2. **Restaurar las dependencias del proyecto:**

```bash
dotnet restore
```

3. **Configurar la base de datos:**

Abre el archivo `FitTrack.Api/appsettings.json` y actualiza la cadena de conexión con los datos de tu servidor SQL:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=TU_SERVIDOR;Database=FitTrackDB;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

4. **Configurar las variables de entorno** (ver la sección siguiente).

5. **Aplicar las migraciones para crear la base de datos.** Las migraciones viven en `FitTrack.Core`, por eso hay que indicar los proyectos:

```bash
dotnet ef database update --project FitTrack.Core --startup-project FitTrack.Api
```

6. **Ejecutar la API:**

```bash
dotnet run --project FitTrack.Api
```

La API queda disponible en `http://localhost:5262`. Con el perfil `https` (`dotnet run --project FitTrack.Api --launch-profile https`) se abre Swagger en `https://localhost:7116/swagger`.

7. **(Opcional) Ejecutar el Enviador de correos:**

```bash
dotnet run --project FitTrack.Enviador
```

## Frontend

El proyecto `FitTrack.Web` implementa la interfaz web con React, Vite, Tailwind CSS v4, React Router y Recharts.

Para levantarlo en desarrollo desde **PowerShell**:

```powershell
cd FitTrack.Web; npm install; npm run dev
```

* La aplicación queda disponible en `http://localhost:5173`.
* La API (`FitTrack.Api`) debe estar levantada (por defecto en `http://localhost:5262`, configurable mediante `VITE_API_URL` en `FitTrack.Web/.env`). La política CORS de la API (`Frontend`) permite peticiones desde el origen `http://localhost:5173`.
* La sesión se valida y cierra mediante `GET /api/auth/yo` y `POST /api/auth/logout`.

### Pantallas y endpoints utilizados

| Pantalla | Ruta | Acceso | Endpoints que usa |
|---|---|---|---|
| Login | `/login` | Público | `POST /api/auth/login`, `GET /api/auth/yo` |
| Registro | `/registro` | Público | `POST /api/auth/registro` |
| Reenviar activación | `/reenviar-activacion` | Público | `POST /api/auth/reenviar-activacion` |
| Recuperar contraseña | `/recuperar-contrasena` | Público | `POST /api/contrasena/recuperar` |
| Restablecer contraseña | `/restablecer-contrasena` | Público | `POST /api/contrasena/restablecer` |
| Dashboard (Resumen de hoy) | `/` | Sesión | `GET /api/resumen/hoy`, `GET /api/alimentos`, `POST /api/resumen/comida`, `POST /api/resumen/cerrar` |
| Alimentos | `/alimentos` | Sesión | `GET /api/alimentos`, `POST /api/alimentos` (Administrador), `POST /api/alimentos/personalizado`, `PUT /api/alimentos/{id}`, `DELETE /api/alimentos/{id}` |
| Documentos | `/documentos` | Sesión | `GET /api/documentos`, `POST /api/documentos`, `GET /api/documentos/{id}/descargar`, `DELETE /api/documentos/{id}` |
| Historial | `/historial` | Sesión (permiso `VerEstadisticas`) | `GET /api/resumen/historial`, `POST /api/permisos` |
| Permisos | `/permisos` | Sesión | `GET /api/permisos/pendientes`, `POST /api/permisos`, `POST /api/permisos/{id}/aprobar` (Administrador), `POST /api/permisos/{id}/rechazar` (Administrador), `GET /api/permisos/accion-protegida` |
| Usuarios | `/usuarios` | Solo Administrador | `GET /api/usuarios`, `PUT /api/usuarios/{id}/rol`, `POST /api/usuarios/{id}/desactivar`, `POST /api/usuarios/{id}/reactivar`, `POST /api/usuarios/{id}/forzar-restablecimiento` |
| Perfil | `/perfil` | Sesión | `GET /api/perfil`, `PUT /api/perfil` |
| Mi cuenta | `/cuenta` | Sesión | `POST /api/contrasena/cambiar`, `POST /api/auth/logout` |

## Flujo de uso (de extremo a extremo)

Este recorrido cubre todo lo que hace la aplicación, en el orden en que lo usa una persona nueva:

1. **Preparar la base y el Administrador.** Aplica las migraciones y define `FITTRACK_ADMIN_CORREO` y `FITTRACK_ADMIN_CLAVE` antes de arrancar la Api. Al iniciar se crea (si no existe) un Administrador ya activo. El catálogo de alimentos se carga en segundo plano.
2. **Registro.** `POST /api/auth/registro` con `{ "correo", "clave" }` crea una cuenta **inactiva** y encola el correo de activación.
3. **Activación.** El usuario abre el enlace `GET /api/auth/activar?token=...` del correo. Sin SMTP real, ejecuta el Enviador con `SMTP_MODO=consola` y copia el enlace de los logs (ver [Contenedor](#contenedor)). Si el enlace vence, `POST /api/auth/reenviar-activacion` genera uno nuevo.
4. **Inicio de sesión.** `POST /api/auth/login` con `{ "correo", "clave" }` devuelve el token; se envía en cada petición como `Authorization: Bearer <token>`. `GET /api/auth/yo` valida la sesión y `POST /api/auth/logout` la cierra.
5. **Perfil y metas.** `PUT /api/perfil` guarda peso, altura, edad, sexo, nivel de actividad y objetivo, y calcula calorías y macros. `GET /api/perfil` los devuelve. Sin perfil no se pueden registrar comidas.
6. **Alimentos.** `GET /api/alimentos?buscar=...` lista los básicos (incluido el catálogo inicial) y los personalizados del usuario. Un Administrador crea básicos con `POST /api/alimentos`; cualquier usuario crea los suyos con `POST /api/alimentos/personalizado`. `PUT` y `DELETE` respetan las reglas de propiedad descritas abajo.
7. **Comidas y resumen del día.** `POST /api/resumen/comida` con `{ "alimentoId", "gramos" }` acumula la porción en el `ResumenDiario` de hoy y lo pasa a `DentroDeMeta` o `Excedido` según corresponda. `GET /api/resumen/hoy` muestra consumido, metas, restante y las comidas del día.
8. **Cierre del día.** Es una acción del usuario: `POST /api/resumen/cerrar` pasa el día a `Cerrado` (estado terminal) y desde ese momento no admite más comidas.
9. **Permisos.** Un usuario `Estandar` solicita `ExportarDatos` o `VerEstadisticas` con `POST /api/permisos`. Un Administrador las revisa en `GET /api/permisos/pendientes` y las resuelve con `POST /api/permisos/{id}/aprobar` o `POST /api/permisos/{id}/rechazar`.
10. **Historial y promedios.** Con el permiso `VerEstadisticas` aprobado, `GET /api/resumen/historial` devuelve los días registrados y `GET /api/resumen/promedio?periodo=semana|mes` los promedios de 7 o 30 días.
11. **Documentos.** `POST /api/documentos` sube un archivo (máx. 10 MB), `GET /api/documentos` lista los metadatos, `GET /api/documentos/{id}/descargar` devuelve el archivo y `DELETE /api/documentos/{id}` hace borrado lógico. Un Estándar solo ve los suyos; el Administrador ve todos.
12. **Notificaciones y correos.** Las solicitudes de permiso y el día `Excedido` generan notificaciones internas (`GET /api/notificaciones`) y, salvo que el usuario lo desactive en `PUT /api/notificaciones/preferencias`, un correo en la cola. El Enviador procesa la cola y un Administrador puede revisarla con `GET /api/correos`.
13. **Reportes y auditoría.** `GET /api/reportes/solicitudes-permiso` y `GET /api/reportes/dias-por-estado` agregan datos por rango de fechas (el Estándar ve solo los suyos). `GET /api/auditoria` (solo Administrador) muestra el historial de acciones sensibles, que es de solo adición.

## Variables de entorno

Ninguna clave ni contraseña se escribe en el código. Toda la configuración sensible se lee de variables de entorno.

| Variable | Usada por | ¿Obligatoria? | Descripción |
|---|---|---|---|
| `FITTRACK_URL_BASE` | Api | No (por defecto `http://localhost:5262`) | Dirección base que se usa para armar los enlaces de los correos (activación y recuperación). |
| `FITTRACK_ADMIN_CORREO` | Api | No | Correo del primer Administrador. |
| `FITTRACK_ADMIN_CLAVE` | Api | No | Contraseña del primer Administrador (debe cumplir la política de contraseñas). |
| `FITTRACK_RUTA_DOCUMENTOS` | Api | No (por defecto `documentos`) | Carpeta donde se guardan los archivos subidos por los usuarios. Si es relativa se resuelve contra el directorio desde donde se ejecuta la Api. En Compose vale `/app/documentos` (volumen `fittrack_documentos`). |
| `FITTRACK_CONEXION` | Enviador | Sí | Cadena de conexión a SQL Server (la misma base que usa la Api). |
| `SMTP_MODO` | Enviador | No (por defecto envía por SMTP) | Con el valor `consola` los correos se imprimen en los logs en lugar de enviarse, útil para probar sin servidor de correo. Cualquier otro valor envía por SMTP. |
| `SMTP_HOST` | Enviador | Sí (salvo en modo `consola`) | Servidor SMTP (ej. `smtp.gmail.com`). |
| `SMTP_PUERTO` | Enviador | Sí (salvo en modo `consola`) | Puerto SMTP (ej. `587`). La conexión se hace con SSL. |
| `SMTP_USUARIO` | Enviador | Sí (salvo en modo `consola`) | Usuario SMTP; también es el remitente de los correos. |
| `SMTP_CLAVE` | Enviador | Sí (salvo en modo `consola`) | Contraseña o clave de aplicación del usuario SMTP. |
| `MSSQL_SA_PASSWORD` | Compose | Sí (solo con Docker) | Contraseña del usuario `sa` de SQL Server en el contenedor. Compose la usa para la base y para la cadena de conexión de la Api. |

Notas:

* Al ejecutar la Api con `dotnet run`, se carga automáticamente el archivo `.env` de la raíz del repositorio si existe. Las variables que ya estén definidas en el entorno tienen prioridad. Docker Compose lee ese mismo archivo.
* El **Administrador inicial** se crea al arrancar la Api solo si las dos variables `FITTRACK_ADMIN_*` existen, el correo y la clave son válidos, ese correo aún no está registrado y las migraciones ya fueron aplicadas. Se crea ya activo.
* `FITTRACK_RUTA_DOCUMENTOS` y `FITTRACK_CONEXION` están en `.env.example` para uso local. Con Docker Compose no hace falta definirlas: el `docker-compose.yml` las sobrescribe con la ruta del volumen y la conexión al servicio `db`.
* Si falta alguna variable del **Enviador**, el programa avisa y termina sin enviar nada.

Ejemplo en PowerShell (solo para la sesión actual):

```powershell
$env:FITTRACK_ADMIN_CORREO = "admin@ejemplo.com"
$env:FITTRACK_ADMIN_CLAVE = "Admin12345"
$env:FITTRACK_CONEXION = "Server=localhost;Database=FitTrackDB;Trusted_Connection=True;TrustServerCertificate=True;"
$env:SMTP_HOST = "smtp.gmail.com"
$env:SMTP_PUERTO = "587"
$env:SMTP_USUARIO = "tu_correo@gmail.com"
$env:SMTP_CLAVE = "tu_clave_de_aplicacion"
```

Ejemplo en Bash (Linux/macOS):

```bash
export FITTRACK_ADMIN_CORREO="admin@ejemplo.com"
export FITTRACK_ADMIN_CLAVE="Admin12345"
export FITTRACK_CONEXION="Server=localhost;Database=FitTrackDB;Trusted_Connection=True;TrustServerCertificate=True;"
export SMTP_HOST="smtp.gmail.com"
export SMTP_PUERTO="587"
export SMTP_USUARIO="tu_correo@gmail.com"
export SMTP_CLAVE="tu_clave_de_aplicacion"
```

> No subas archivos `.env` ni claves al repositorio. El `.gitignore` ya excluye los archivos `*.env`.

## Contenedor

La Api, el servicio web (`web`), SQL Server y el Enviador se levantan juntos con Docker. El único requisito es tener **Docker Desktop** instalado y en ejecución.

1. Crea tu archivo `.env` a partir del ejemplo (el `.env` no se sube al repositorio):

   ```powershell
   Copy-Item .env.example .env
   ```

   ```bash
   cp .env.example .env
   ```

   > Las credenciales de `.env.example` son solo de ejemplo para uso local. Para cualquier otro uso, cámbialas en tu `.env`.

2. Levanta los servicios:

   ```bash
   docker compose up --build
   ```

   La primera vez tarda un poco, porque SQL Server debe arrancar y pasar su *healthcheck* antes de que arranque la Api, además de compilarse la imagen.

3. El servicio web (`web`) responde en `http://localhost:5173`, la Api responde en `http://localhost:5262` y Swagger está en `http://localhost:5262/swagger`.

4. Para detenerlo:

   * `docker compose down`: apaga los contenedores, pero **los datos se conservan** en los volúmenes.
   * `docker compose down -v`: además borra los volúmenes, así que también se borran la base de datos y los documentos.

El **Enviador** corre solo, sin pasos manuales: revisa la cola de correos cada 15 segundos dentro de su propio contenedor.

* Con `SMTP_MODO=consola` (el valor del `.env.example`) los correos de activación y recuperación no se envían: se imprimen en los logs. Se leen con:

  ```bash
  docker compose logs enviador
  ```

  El enlace o el código se usa tal cual aparece en el log.
* Con cualquier otro valor de `SMTP_MODO`, los correos se envían por SMTP real usando las variables `SMTP_*` del `.env`.

Los dos volúmenes con nombre son:

* `fittrack_sqldata`: los datos de SQL Server (montado en `/var/opt/mssql`).
* `fittrack_documentos`: los documentos subidos (montado en `/app/documentos`).

El **Administrador inicial** se crea al arrancar la Api con `FITTRACK_ADMIN_CORREO` y `FITTRACK_ADMIN_CLAVE` del `.env`. Solo se publican los puertos `5173` (servicio web) y `5262` (Api); SQL Server y el Enviador no son accesibles desde fuera.

## Correos: cómo funcionan

La Api **nunca envía correos directamente**: deja cada mensaje como una fila *Pendiente* en la tabla `CorreosEnCola`. El proyecto `FitTrack.Enviador` toma los pendientes, los envía por SMTP y los marca como *Enviado*. Si un envío falla, incrementa `Intentos`, guarda `FechaUltimoIntento` y `UltimoError`, y tras un máximo de **3 intentos** marca el correo como *Fallido* para no reintentarlo más. Ejecutar el Enviador varias veces no duplica correos ya enviados.

Por eso, para que el registro de usuarios, la recuperación de contraseña y las notificaciones por correo lleguen al destinatario, hay que ejecutar el Enviador con las variables SMTP configuradas.

## Notificaciones

El sistema genera notificaciones internas para el usuario (consultables desde la API) y, si el usuario tiene activada la preferencia de correo (`NotificarPorCorreo = true`, valor por defecto), también encola un correo en `CorreosEnCola`. El máximo de intentos de envío en la cola es **3**.

### Eventos y cómo provocar cada uno

1. **Nueva solicitud de permiso** (`POST /api/permisos`):
   1. Inicia sesión como un usuario `Estandar`.
   2. Envía `POST /api/permisos` con `{ "permiso": "ExportarDatos" }`.
   3. Cada `Administrador` activo recibe una notificación `"Nueva solicitud de permiso"` y los usuarios `Estandar` no la reciben.
2. **Solicitud aprobada o rechazada** (`POST /api/permisos/{id}/aprobar` o `POST /api/permisos/{id}/rechazar`):
   1. Inicia sesión como `Administrador`.
   2. Aprueba la solicitud con `POST /api/permisos/{id}/aprobar` o recházala con `POST /api/permisos/{id}/rechazar` enviando `{ "motivo": "..." }`.
   3. Solo el solicitante recibe una notificación `"Solicitud aprobada"` o `"Solicitud rechazada"` (incluyendo el motivo cuando es rechazada).
3. **Día excedido** (`POST /api/resumen/comida`):
   1. Inicia sesión con un usuario que tenga perfil creado (`PUT /api/perfil`).
   2. Registra una comida con `POST /api/resumen/comida` que haga superar cualquiera de las metas del día (`Calorias`, `Proteina`, `Carbohidratos` o `Grasas`).
   3. El día pasa a `Excedido` y el usuario recibe una notificación `"Día excedido"` (y un correo en cola si no desactivó la preferencia). Si registra otra comida el mismo día no se genera una segunda notificación.

### Endpoints de notificaciones y cola de correos

| Método | Ruta | Acceso | Descripción |
|---|---|---|---|
| GET | `/api/notificaciones?soloNoLeidas=false` | Sesión | Lista las notificaciones propias (de la más nueva a la más vieja): `{ id, titulo, mensaje, leida, fechaCreacion }`. Con `?soloNoLeidas=true` devuelve solo las no leídas. |
| POST | `/api/notificaciones/{id}/leer` | Sesión | Marca la notificación como leída (`200 OK` `{ "mensaje" }`). Si no existe o pertenece a otro usuario devuelve `400 BadRequest` `{ "mensaje": "Notificación no encontrada." }`. |
| GET | `/api/notificaciones/preferencias` | Sesión | Devuelve si el usuario recibe correos por notificaciones: `{ "correo": true }`. |
| PUT | `/api/notificaciones/preferencias` | Sesión | Activa o desactiva el envío por correo para notificaciones: `{ "correo": false }` → `200 OK` `{ "mensaje" }`. |
| GET | `/api/correos` | Solo Administrador (`403` para Estándar) | Lista la cola de correos (del más nuevo al más viejo): `id`, `destinatario`, `asunto`, `estado` (`Pendiente`, `Enviado` o `Fallido`), `intentos`, `fechaCreacion`, `fechaEnvio`, `fechaUltimoIntento` y `ultimoError` (nunca devuelve el cuerpo). |

### Procesador de la cola de correos

* **Con Docker Compose:** el servicio `enviador` procesa la cola automáticamente cada 15 segundos. Puedes ver los envíos con:

  ```powershell
  docker compose logs enviador
  ```

* **Localmente con .NET:** el Enviador lee las variables directamente del entorno y **no** carga el archivo `.env`. Expórtalas en la misma terminal antes de ejecutar una pasada manual:

  ```powershell
  $env:FITTRACK_CONEXION = "Server=localhost;Database=FitTrackDB;Trusted_Connection=True;TrustServerCertificate=True;"
  $env:SMTP_MODO = "consola"
  dotnet run --project FitTrack.Enviador
  ```

  Con `SMTP_MODO=consola` no hace falta configurar `SMTP_HOST`, `SMTP_PUERTO`, `SMTP_USUARIO` ni `SMTP_CLAVE`. Con Docker Compose estas variables las inyecta el propio `docker-compose.yml`.

### Cómo provocar un fallo de envío (máximo 3 intentos)

1. En tu archivo `.env` local (sin subirlo ni usar credenciales reales), configura un servidor SMTP inalcanzable con valores de relleno:

   ```env
   SMTP_MODO=smtp
   SMTP_HOST=localhost
   SMTP_PUERTO=2525
   SMTP_USUARIO=usuario_prueba@ejemplo.com
   SMTP_CLAVE=clave_de_relleno
   ```

2. Recrea el contenedor del enviador para que tome las variables nuevas:

   ```powershell
   docker compose up -d --force-recreate enviador
   ```

3. Provoca una notificación (por ejemplo, creando una solicitud con `POST /api/permisos`).
4. Tras aproximadamente un minuto (el enviador corre cada 15 segundos), consulta `GET /api/correos` como `Administrador`: verás el correo con `estado: "Fallido"`, `intentos: 3`, `fechaUltimoIntento` y el detalle del error en `ultimoError`, y no se volverá a intentar.

## Reportes

Los reportes se calculan con agregación en la base de datos (`GroupBy`), así que devuelven una fila por categoría en lugar del listado completo de registros. Un usuario `Estandar` solo ve sus propios datos; un `Administrador` ve los de todos.

El reporte de días por estado responde: **"¿cuántos días terminé dentro de la meta o excedido y con cuántas calorías en promedio?"**.

### Endpoints de reportes

| Método | Ruta | Acceso | Descripción |
|---|---|---|---|
| GET | `/api/reportes/solicitudes-permiso?desde=2026-11-01&hasta=2026-11-30` | Sesión | Totales de solicitudes de permiso agrupados por estado: `{ estado, total }`. El Estándar solo ve las suyas; el Administrador ve todas. |
| GET | `/api/reportes/dias-por-estado?desde=2026-11-01&hasta=2026-11-30` | Sesión | Días de resumen agrupados por estado con el promedio de calorías: `{ estado, dias, promedioCalorias }`. El Estándar solo ve sus días; el Administrador ve los de todos. |

`desde` y `hasta` son opcionales. El día `hasta` se incluye completo. Si ambos vienen y `desde` es mayor que `hasta`, responde `400 BadRequest` `{ "mensaje": "La fecha desde no puede ser mayor que hasta." }`.

Ejemplos en PowerShell (con el token de la sesión en `$token`):

```powershell
# Solicitudes de permiso por estado en noviembre de 2026
Invoke-RestMethod "http://localhost:5262/api/reportes/solicitudes-permiso?desde=2026-11-01&hasta=2026-11-30" -Headers @{ Authorization = "Bearer $token" }

# Días por estado en la primera quincena de noviembre de 2026
Invoke-RestMethod "http://localhost:5262/api/reportes/dias-por-estado?desde=2026-11-01&hasta=2026-11-15" -Headers @{ Authorization = "Bearer $token" }
```

## Auditoría

Cada operación sensible del sistema registra un paso en el historial de auditoría (`GET /api/auditoria`). El historial es de **solo adición**: no existe ninguna operación que lo edite o borre, y los registros sobreviven a un `docker compose down` (sin `-v`).

### Qué guarda cada registro

Cada registro contiene:

| Campo | Descripción |
|---|---|
| `UsuarioId` | Quién realizó la acción (el usuario autenticado que hizo la petición). |
| `Accion` | Nombre de la acción (`AprobarSolicitud`, `RechazarSolicitud`, `SubirDocumento`, `EliminarDocumento`, `CambiarRol`, `DesactivarUsuario`, `ReactivarUsuario`, `RestablecerContrasenaPropio`, `RestablecerContrasenaForzado`). |
| `Entidad` | Sobre qué tipo de registro se actuó (`SolicitudPermiso`, `Documento`, `Usuario`). |
| `EntidadId` | El identificador del registro afectado. |
| `Fecha` | Fecha y hora en UTC en que se realizó la acción. |
| `ValorAnterior` | Valor antes del cambio (o `(ninguno)` / `[oculto]` cuando no aplica). |
| `ValorNuevo` | Valor después del cambio (o `[oculto]` para contraseñas). |

**Importante:** el historial **nunca** guarda contraseñas, hashes, códigos de recuperación ni tokens. En los restablecimientos de contraseña ambos valores se registran como `[oculto]`.

### Cómo provocar cada evento

1. **Aprobar una solicitud** (`POST /api/permisos/{id}/aprobar`):
   1. Inicia sesión como `Administrador`.
   2. Envía `POST /api/permisos/{id}/aprobar`.
   3. Se registra `AprobarSolicitud` sobre `SolicitudPermiso`, con el estado anterior y el nuevo (`Aplicada`).

2. **Rechazar una solicitud** (`POST /api/permisos/{id}/rechazar`):
   1. Inicia sesión como `Administrador`.
   2. Envía `POST /api/permisos/{id}/rechazar` con `{ "motivo": "..." }`.
   3. Se registra `RechazarSolicitud` sobre `SolicitudPermiso`, con el estado anterior y el nuevo (`Rechazada`).

3. **Subir un documento** (`POST /api/documentos`):
   1. Inicia sesión con cualquier usuario.
   2. Envía `POST /api/documentos` con el archivo en el campo `archivo` (form-data).
   3. Se registra `SubirDocumento` sobre `Documento`, con valor anterior `(ninguno)` y el nombre del archivo como valor nuevo.

4. **Eliminar un documento** (`DELETE /api/documentos/{id}`):
   1. Inicia sesión con el dueño del documento (o un `Administrador`).
   2. Envía `DELETE /api/documentos/{id}`.
   3. Se registra `EliminarDocumento` sobre `Documento`, con `False` → `True` (borrado lógico).

5. **Cambiar el rol de un usuario** (`PUT /api/usuarios/{id}/rol`):
   1. Inicia sesión como `Administrador`.
   2. Envía `PUT /api/usuarios/{id}/rol` con `{ "rol": "Administrador" }`.
   3. Se registra `CambiarRol` sobre `Usuario`, con el rol anterior y el nuevo.

6. **Desactivar un usuario** (`POST /api/usuarios/{id}/desactivar`):
   1. Inicia sesión como `Administrador`.
   2. Envía `POST /api/usuarios/{id}/desactivar`.
   3. Se registra `DesactivarUsuario` sobre `Usuario`, con `Activo = True` → `Activo = False`.

7. **Reactivar un usuario** (`POST /api/usuarios/{id}/reactivar`):
   1. Inicia sesión como `Administrador`.
   2. Envía `POST /api/usuarios/{id}/reactivar`.
   3. Se registra `ReactivarUsuario` sobre `Usuario`, con `Activo = False` → `Activo = True`.

8. **Restablecer contraseña (como el propio usuario)** (`POST /api/contrasena/restablecer`):
   1. Solicita un código con `POST /api/contrasena/recuperar` con `{ "correo": "..." }`.
   2. Envía `POST /api/contrasena/restablecer` con `{ "codigo": "...", "claveNueva": "..." }`.
   3. Se registra `RestablecerContrasenaPropio` sobre `Usuario`, con ambos valores `[oculto]`.

9. **Restablecer contraseña (como Administrador)** (`POST /api/usuarios/{id}/forzar-restablecimiento`):
   1. Inicia sesión como `Administrador`.
   2. Envía `POST /api/usuarios/{id}/forzar-restablecimiento`.
   3. Se registra `RestablecerContrasenaForzado` sobre `Usuario`, con ambos valores `[oculto]`.

### Consultar el historial (`GET /api/auditoria`)

Solo los `Administrador` pueden consultarlo. La fecha `hasta` incluye el día completo.

Ejemplos en PowerShell (con el token de la sesión en `$token`):

```powershell
# Sin filtro: todo el historial
Invoke-RestMethod "http://localhost:5262/api/auditoria" -Headers @{ Authorization = "Bearer $token" }

# Filtrar por el usuario que actuó
Invoke-RestMethod "http://localhost:5262/api/auditoria?usuarioId=2" -Headers @{ Authorization = "Bearer $token" }

# Filtrar por entidad
Invoke-RestMethod "http://localhost:5262/api/auditoria?entidad=Documento" -Headers @{ Authorization = "Bearer $token" }

# Filtrar por rango de fechas (el día "hasta" se incluye completo)
Invoke-RestMethod "http://localhost:5262/api/auditoria?desde=2026-11-01&hasta=2026-11-30" -Headers @{ Authorization = "Bearer $token" }
```

- Un usuario `Estandar` que consulte `GET /api/auditoria` recibe `403 Forbidden` `{ "mensaje": "No tienes permiso." }`.
- Si `desde` es mayor que `hasta`, responde `400 BadRequest` `{ "mensaje": "La fecha desde no puede ser mayor que hasta." }`.

### Persistencia del historial

El historial no tiene operaciones de edición ni de borrado: solo se agregan registros. Los datos se guardan en la base de datos, por lo que sobreviven a un `docker compose down` (sin `-v`); solo se pierden si se usa `docker compose down -v` (que borra el volumen de datos).

---

## Reglas de seguridad

* **Contraseñas:** mínimo 8 caracteres, con al menos una letra y un número. Se guardan con hash BCrypt (con sal), nunca en texto plano.
* **Correo:** siempre se guarda en minúsculas y es único.
* **Activación:** toda cuenta nueva nace inactiva y se activa con un enlace enviado por correo (vence en 24 horas, sirve una sola vez).
* **Bloqueo por intentos:** 5 fallos de contraseña seguidos bloquean la cuenta durante 15 minutos.
* **Sesiones:** el login devuelve un token que dura 8 horas y se envía en cada petición con el encabezado `Authorization: Bearer <token>`. El logout, el cambio o restablecimiento de contraseña y la desactivación del usuario cierran las sesiones abiertas.
* **Recuperación de contraseña:** el código llega por correo, vence en 1 hora y sirve una sola vez. La Api responde igual exista o no el correo, para no revelar qué cuentas existen.
* **Roles:** `Estandar` (por defecto) y `Administrador`. Un Administrador no puede cambiar su propio rol ni desactivarse a sí mismo.
* **Códigos de respuesta:** `401` si no hay sesión válida y `403` si hay sesión pero falta el rol necesario.

## Endpoints

Salvo la descarga de documentos (`GET /api/documentos/{id}/descargar`, que devuelve el archivo), todas las respuestas son JSON. Los endpoints marcados con *Sesión* requieren el encabezado `Authorization: Bearer <token>`.

### Autenticación (`/api/auth`)

| Método | Ruta | Acceso | Descripción |
|---|---|---|---|
| POST | `/api/auth/registro` | Público | Crea una cuenta inactiva y encola el correo de activación. Cuerpo: `{ "correo", "clave" }`. |
| GET | `/api/auth/activar?token=...` | Público | Activa la cuenta con el token del correo. |
| POST | `/api/auth/reenviar-activacion` | Público | Reenvía el enlace de activación. Cuerpo: `{ "correo" }`. |
| POST | `/api/auth/login` | Público | Inicia sesión y devuelve el token. Cuerpo: `{ "correo", "clave" }`. |
| GET | `/api/auth/yo` | Sesión | Devuelve los datos del usuario autenticado. |
| POST | `/api/auth/logout` | Sesión | Cierra la sesión actual. |

### Contraseñas (`/api/contrasena`)

| Método | Ruta | Acceso | Descripción |
|---|---|---|---|
| POST | `/api/contrasena/recuperar` | Público | Envía un código de recuperación al correo. Cuerpo: `{ "correo" }`. |
| POST | `/api/contrasena/restablecer` | Público | Define una nueva contraseña con el código. Cuerpo: `{ "codigo", "claveNueva" }`. |
| POST | `/api/contrasena/cambiar` | Sesión | Cambia la propia contraseña. Cuerpo: `{ "claveActual", "claveNueva" }`. |

### Perfil (`/api/perfil`) — Sesión

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/perfil` | Devuelve el perfil y las metas calculadas (`404` si aún no existe). |
| PUT | `/api/perfil` | Crea o actualiza el perfil y recalcula las metas. |

Cuerpo de ejemplo para `PUT /api/perfil`:

```json
{
  "edad": 25,
  "peso": 165,
  "altura": 70,
  "sexo": "Masculino",
  "nivelActividad": "Moderado",
  "objetivo": "Deficit"
}
```

Valores aceptados:

| Campo | Valores / rango |
|---|---|
| `edad` | 15 a 100 años |
| `peso` | 66 a 660 libras |
| `altura` | 39 a 98 pulgadas totales (5 pies 10 pulgadas = 70) |
| `sexo` | `Masculino`, `Femenino` |
| `nivelActividad` | `Sedentario`, `Ligero`, `Moderado`, `Alto` |
| `objetivo` | `Deficit`, `Mantenimiento`, `Superavit` |

### Administración de usuarios (`/api/usuarios`) — solo Administrador

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/usuarios` | Lista los usuarios (id, correo, rol y estado). |
| PUT | `/api/usuarios/{id}/rol` | Cambia el rol. Cuerpo: `{ "rol": "Administrador" }`. |
| POST | `/api/usuarios/{id}/desactivar` | Desactiva al usuario y cierra sus sesiones. |
| POST | `/api/usuarios/{id}/reactivar` | Reactiva al usuario. |
| POST | `/api/usuarios/{id}/forzar-restablecimiento` | Invalida su contraseña y le envía un código de recuperación. |

### Documentos (`/api/documentos`) — Sesión

| Método | Ruta | Descripción |
|---|---|---|
| POST | `/api/documentos` | Sube un archivo. Va como `form-data` en el campo `archivo` y el máximo es 10 MB → `200 OK` `{ "mensaje": "Documento subido." }`. `400 BadRequest` con "Debes adjuntar un archivo.", "El archivo está vacío." o "El archivo supera el tamaño máximo de 10 MB." |
| GET | `/api/documentos` | Sin cuerpo → `200 OK` con la lista de `{ id, nombre, tipo, tamano, fecha, usuarioId }`. El Administrador ve todos los documentos; un Estándar solo los suyos. |
| GET | `/api/documentos/{id}/descargar` | Devuelve el archivo con su nombre y su tipo originales. `404 NotFound` `{ "mensaje": "Documento no encontrado." }` si no existe, es de otro usuario, está eliminado o ya no está en disco. |
| DELETE | `/api/documentos/{id}` | Borrado lógico → `200 OK` `{ "mensaje": "Documento eliminado." }`. `400 BadRequest` con "Documento no encontrado." si no existe o es de otro usuario. |

Notas:

* En la base de datos solo se guardan los metadatos (tabla `Documentos`); el contenido va a disco con un nombre GUID.
* El borrado es lógico: el registro deja de listarse y de descargarse, pero el archivo sigue en disco.

### Reportes (`/api/reportes`) — Sesión

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/reportes/solicitudes-permiso?desde=2026-11-01&hasta=2026-11-30` | Solicitudes de permiso agrupadas por estado: `{ estado, total }`. El Estándar solo ve las suyas; el Administrador ve todas. |
| GET | `/api/reportes/dias-por-estado?desde=2026-11-01&hasta=2026-11-30` | Días de resumen agrupados por estado con el promedio de calorías: `{ estado, dias, promedioCalorias }`. El Estándar solo ve sus días; el Administrador ve los de todos. |

`desde` y `hasta` son opcionales. Si `desde` es mayor que `hasta`, responde `400 BadRequest`.

## Cálculo de metas

`CalculadoraMetas` usa la fórmula **Mifflin-St Jeor** (con peso en libras y altura en pulgadas):

1. **TMB** = `4.536 × peso(lb) + 15.875 × altura(in) − 5 × edad` y luego `+5` (hombre) o `−161` (mujer).
2. **Calorías de mantenimiento** = TMB × factor de actividad: Sedentario `1.2`, Ligero `1.375`, Moderado `1.55`, Alto `1.725`.
3. **Ajuste por objetivo:** Déficit `−500`, Superávit `+300`, Mantenimiento `0`. El mínimo de seguridad es **1200 kcal**.
4. **Macros:**
   * Proteína: 1 g por libra de peso.
   * Grasas: 25 % de las calorías (9 kcal por gramo).
   * Carbohidratos: las calorías restantes después de proteína y grasas (4 kcal por gramo).
5. Las calorías se redondean a entero y los macros a 1 decimal.

## Máquina de estados del ResumenDiario

Cada día, el usuario tiene un `ResumenDiario` con estos estados: `EnProgreso` (inicial), `DentroDeMeta`, `Excedido` y `Cerrado` (terminal). Las transiciones se declaran en un único lugar (`FitTrack.Negocio/Resumenes/TransicionesResumen.cs`) y el estado solo puede cambiar mediante `ResumenDiario.CambiarEstado`. Un día cerrado no se reabre y un día excedido no vuelve a `DentroDeMeta`.

Detalle completo en [`docs/maquina-de-estados.md`](docs/maquina-de-estados.md).

## Funcionalidades del negocio

Todas requieren sesión (`Authorization: Bearer <token>`). Los cuerpos van en el cuerpo de la petición y las respuestas son JSON.

| Funcionalidad | Ruta | Quién | Cómo provocarla |
|---|---|---|---|
| Perfil | `PUT /api/perfil` | Cualquier usuario con sesión | Cuerpo: `{ "edad": 25, "peso": 165, "altura": 70, "sexo": "Masculino", "nivelActividad": "Moderado", "objetivo": "Deficit" }` → `200 OK` con el perfil y las metas calculadas. `400 BadRequest` si algún dato está fuera de rango. |
| Crear alimento | `POST /api/alimentos` | Solo Administrador (`403` para un Estándar) | Crea un alimento básico (lo ven todos). Cuerpo: `{ "nombre": "Pollo", "caloriasPor100g": 165, "proteinaPor100g": 31, "carbohidratosPor100g": 0, "grasasPor100g": 3.6 }` → `200 OK` `{ "mensaje": "Alimento guardado." }`. `400 BadRequest` si el nombre está vacío o algún valor es negativo. |
| Listar alimentos | `GET /api/alimentos?buscar=...` | Cualquier usuario con sesión | Sin cuerpo → `200 OK` con los alimentos básicos y los propios del usuario: `{ id, nombre, caloriasPor100g, proteinaPor100g, carbohidratosPor100g, grasasPor100g, personalizado }` (`personalizado` es `true` para los alimentos propios). Devuelve como máximo 50, primero los propios y luego los básicos, ordenados por nombre. `buscar` es opcional y filtra por nombre sin distinguir mayúsculas. |
| Crear alimento personalizado | `POST /api/alimentos/personalizado` | Cualquier usuario con sesión | Mismo cuerpo que el básico → `200 OK` `{ "mensaje": "Alimento guardado." }`. El alimento queda asociado al usuario que lo crea y solo él lo ve. |
| Editar alimento | `PUT /api/alimentos/{id}` | Cualquier usuario con sesión (cada uno edita sus alimentos personalizados; el Administrador también edita los básicos) | Mismo cuerpo que al crear → `200 OK` `{ "mensaje": "Alimento actualizado." }`. `400 BadRequest` con "Alimento no encontrado." si no existe o es de otro usuario, o "Solo un Administrador puede modificar alimentos básicos." si es un alimento básico y quien pide no es Administrador. |
| Borrar alimento | `DELETE /api/alimentos/{id}` | Cualquier usuario con sesión (mismas reglas que al editar) | Sin cuerpo → `200 OK` `{ "mensaje": "Alimento borrado." }`. `400 BadRequest` con "Alimento no encontrado.", "Solo un Administrador puede modificar alimentos básicos." o "No se puede borrar: el alimento ya se usó en comidas registradas." si ya tiene comidas. |
| Registrar comida | `POST /api/resumen/comida` | Cualquier usuario con sesión y perfil creado | Cuerpo: `{ "alimentoId": 1, "gramos": 150 }` → `200 OK` `{ "mensaje": "Comida registrada. Estado del día: DentroDeMeta." }`. `400 BadRequest` con "Primero crea tu perfil." si no hay perfil, "Alimento no encontrado." si el id no existe o "El día está cerrado." si ya se cerró. |
| Cerrar día | `POST /api/resumen/cerrar` | Cualquier usuario con sesión | Sin cuerpo → `200 OK` `{ "mensaje": "Día cerrado." }`. `400 BadRequest` con "Hoy no has registrado comidas." si no hay resumen de hoy o "El día no se puede cerrar en su estado actual." si ya está cerrado. |
| Historial | `GET /api/resumen/historial` | Usuarios con el permiso `VerEstadisticas` | Sin cuerpo → `200 OK` con la lista de `{ fecha, calorias, proteinas, carbohidratos, grasas, estado }`. Sin el permiso: `403 Forbidden` `{ "mensaje": "No tienes permiso." }`. |
| Promedios semanal y mensual | `GET /api/resumen/promedio?periodo=semana\|mes` | Usuarios con el permiso `VerEstadisticas` | `semana` = 7 días, `mes` = 30 días → `200 OK` con `{ "periodo": "semana", "diasRegistrados": 2, "promedio": { "calorias": 1500, "proteinas": 120.5, "carbohidratos": 180, "grasas": 55.3 } }`. Sin el permiso: `403 Forbidden` `{ "mensaje": "No tienes permiso." }`. |
| Ver resumen del día | `GET /api/resumen/hoy` | Cualquier usuario con sesión | Sin cuerpo → `200 OK` con `fecha`, `estado`, `consumido`, `metas`, `restante` y las comidas de hoy. `404 NotFound` `{ "mensaje": "Hoy no has registrado comidas." }` si todavía no hay resumen de hoy. |

## Catálogo de alimentos

FitTrack incluye un catálogo inicial de unos 365 alimentos básicos en español, con alimentos comunes y platos de República Dominicana, embebido en `FitTrack.Negocio` (`FitTrack.Negocio/Alimentos/Datos/alimentos-usda-sr-legacy.json`). Los alimentos comunes parten de valores de **USDA FoodData Central SR Legacy** (dominio público) traducidos al español, y los platos dominicanos usan valores realistas por 100 g de porción preparada.

* **Carga automática:** al arrancar la Api (después de aplicar migraciones), se carga como alimentos básicos (`UsuarioCreadorId = null`). Los nombres básicos que ya existen en la base de datos se omiten para no duplicar al reiniciar.
* **Formato:** arreglo JSON con `nombre`, `calorias`, `proteina`, `carbohidratos` y `grasas` por 100 g.

## Estado del proyecto

| Módulo | Estado |
|---|---|
| Control de acceso (registro, activación, login, sesiones, roles) | Implementado |
| Recuperación y cambio de contraseña | Implementado |
| Administración de usuarios | Implementado |
| Gestión de permisos | Implementado |
| Manejador de documentos (subir, listar, descargar, eliminar) | Implementado (`/api/documentos`, metadatos en la tabla `Documentos` y archivos en disco) |
| Cola de correos | Implementado (reintentos hasta un máximo de 3; estados `Pendiente`, `Enviado` y `Fallido`; consulta administrativa en `GET /api/correos`; el Enviador corre en el contenedor o con `dotnet run --project FitTrack.Enviador`) |
| Perfil y cálculo de metas | Implementado |
| ResumenDiario y máquina de estados | Implementado (registrar comida y cerrar día) |
| Catálogo de alimentos (`Alimento`) | Implementado (`POST /api/alimentos`, solo Administrador) |
| Mantenimiento de alimentos (editar y borrar) | Implementado |
| Registro de comidas | Implementado (guardadas una por una en la tabla `RegistroComida`) |
| Historial de resúmenes | Implementado (`GET /api/resumen/historial`, permiso `VerEstadisticas`) |
| Promedios semanal y mensual | Implementado |
| Notificaciones | Implementado (`/api/notificaciones` con preferencias por usuario; el día `Excedido` y las solicitudes de permiso generan una notificación interna y un correo por la cola, que se puede desactivar) |
| Reportes | Implementado (`/api/reportes/solicitudes-permiso` y `/api/reportes/dias-por-estado` con agregación `GroupBy` en la base de datos; el Estándar solo ve sus datos y el Administrador ve todos) |
| Frontend web (`FitTrack.Web`) | Implementado (React, Vite, Tailwind v4, React Router y Recharts) |
| Contenedor Docker | Implementado (`docker compose up --build`) |
| Auditoría | Implementado (`GET /api/auditoria`, historial de solo adición; solo Administrador; sobrevive a `docker compose down` sin `-v`) |

## Gestión de permisos

| RF | Petición (método, ruta, cuerpo, quién) | Resultado esperado |
|---|---|---|
| RF-GP-01 | `POST /api/permisos`<br>Cuerpo: `{ "permiso": "ExportarDatos" }`<br>Quién: cualquier usuario con sesión válida | `200 OK` `{ "mensaje": "Solicitud de permiso creada." }` o `400 BadRequest` si el permiso no es válido. |
| RF-GP-02 | `GET /api/permisos/pendientes`<br>Sin cuerpo<br>Administrador ve todas las pendientes; un Estándar solo las suyas | `200 OK` con lista de `{ id, solicitanteId, permiso, estado, fechaCreacion }`. |
| RF-GP-03 | `POST /api/permisos/{id}/aprobar`<br>Sin cuerpo<br>Quién: solo Administrador | `200 OK` `{ "mensaje": "Permiso aprobado y aplicado." }`. Guarda `ResueltoPorId`, `FechaResolucion` y crea `PermisoUsuario`. |
| RF-GP-04 | `POST /api/permisos/{id}/rechazar`<br>Cuerpo: `{ "motivo": "..." }`<br>Quién: solo Administrador | `200 OK` `{ "mensaje": "Solicitud rechazada." }`. Guarda `ResueltoPorId`, `FechaResolucion` y `MotivoRechazo`. |
| RF-GP-05 | Dentro de `POST /api/permisos/{id}/aprobar`<br>Quién: solo Administrador | Se agrega un `PermisoUsuario` si el solicitante no lo tiene ya, y la solicitud pasa a `Aplicada`. |
| RF-GP-06 | `POST /api/permisos/{id}/aprobar` sobre una solicitud no pendiente<br>Quién: solo Administrador | `400 BadRequest` y no se guarda nada. |
| RF-GP-07 | `POST /api/permisos/{id}/aprobar` siendo el propio solicitante<br>Quién: solo Administrador | `400 BadRequest` "No puedes resolver tu propia solicitud." |

### Comprobar persistencia al reiniciar (RD-09)

1. Como administrador, crea una solicitud con `POST /api/permisos` (queda en estado `Pendiente`).
2. Reinicia la API (`dotnet run --project FitTrack.Api`).
3. Vuelve a consultar `GET /api/permisos/pendientes`: la solicitud creada sigue apareciendo, porque se guardó en la base de datos.

## Pruebas

Ejecuta las pruebas unitarias con:

```bash
dotnet test FitTrack.Tests
```

No necesita una base de datos real ni la Api levantada: usa EF Core InMemory y no accede a internet. La suite cubre:

* **Permisos:** creación, listado según rol, aprobación y rechazo, transiciones válidas y la regla de "no resolver la propia solicitud".
* **Resumen diario y máquina de estados:** transiciones permitidas y prohibidas, estado terminal, registro de comidas y cálculo del estado.
* **Historial y promedios:** exigencia del permiso `VerEstadisticas`, cálculo por rango y periodos sin datos.
* **Notificaciones y cola de correos:** destinatarios, preferencia de correo, una sola notificación por día excedido y validación del destinatario antes de encolar.
* **Reportes:** agregación por estado, alcance según rol, rangos de fecha y el límite `DateOnly.MaxValue`.
* **Auditoría:** cada acción sensible registra valor anterior y nuevo, las contraseñas quedan ocultas y el historial es de solo adición.
* **Alimentos:** filtro por nombre, límite, orden, aislamiento entre usuarios y catálogo inicial (carga, no duplicación y entre 300 y 400 ítems en español).
* **Carga de `.env` (`ArchivoEnv`):** comentarios, comillas y prioridad de las variables ya definidas en el entorno.

La suite incluye las pruebas de regresión de la Asignación 3: `H_01_HastaFechaMaxima_NoLanzaYIncluyeElDia`, `H_02_NotificacionConCorreoInvalido_NoEncolaCorreo` y `H_03_RangoInvertido_LosDosServiciosDeReporteLoRechazan`.

## Defectos

1. `RF_GP_06_Aprobar_DosVecesLaMisma_LaSegundaFallaYSigueAplicada` — comprueba que `AprobarAsync` no salta `CambiarEstado`, valida solo `Rechazada` ni asigna `Estado = Aprobada` directamente.
2. `RF_GP_06_CambiarEstado_AplicadaDesdeRechazada_DevuelveFalseYSigueRechazada`, `RF_GP_06_TransicionesSolicitud_SoloLasPermitidasSonVerdaderas` — comprueban que `TransicionesSolicitud` no permite ir de `Rechazada` a `Aplicada`.
3. `RF_GP_07_Administrador_Rechazar_SuPropiaSolicitud_FallaYSiguePendiente`, `RF_GP_07_Administrador_Aprobar_SuPropiaSolicitud_FallaYSiguePendiente` — comprueban que `ServicioPermisos` conserva las verificaciones de "solicitud propia" en `AprobarAsync` y `RechazarAsync`.
4. `RF_GP_02_Estandar_VeSoloSusPropiaSolicitudes` — comprueba que `ListarPendientesAsync` filtra por `SolicitanteId == consultante.Id` (no `!=`).
5. `RF_GP_06_CambiarEstado_PendienteDesdeAprobada_DevuelveFalseYSigueAprobada`, `RF_GP_06_TransicionesSolicitud_SoloLasPermitidasSonVerdaderas` — comprueban que `TransicionesSolicitud` no permite ir de `Aprobada` a `Pendiente`.
6. `RF_GP_04_Rechazar_ConMotivo_QuedaRechazadaConMotivoYResueltoPor` — comprueba que `RechazarAsync` asigna `solicitud.MotivoRechazo = motivo;`.

### Práctica 3

1. `Transicion_Cerrado_A_EnProgreso_SeRechazaYElEstadoNoCambia` — comprueba que Cerrado → EnProgreso sigue prohibida.
2. `EstadoTerminal_Cerrado_NoTieneSalida` — comprueba que desde Cerrado no se sale a ningún estado.
3. `RegistrarComida_ConTotalSobreLaMeta_QuedaExcedido` — comprueba que una comida que supera la meta deja el día Excedido.
4. `Historial_SinPermisoAprobado_SeRechaza` — comprueba que el historial se rechaza mientras la solicitud no está aprobada.

## Contribuir

Cada funcionalidad va en su propio Pull Request y se describe con la plantilla del repositorio (`PULL_REQUEST_TEMPLATE.md`): **Qué cambia**, **Por qué** (requisito que cubre), **Cómo probarlo** y **Qué NO incluye**.

## Diagrama de flujo
```mermaid
flowchart TD
    subgraph Usuario_Core ["1. Onboarding (Usuario y Perfil)"]
        A[Registro de Usuario] --> A2["Completar perfil (peso, altura, edad, sexo, nivel de actividad y objetivo)"]
        A2 --> B[Cálculo de Metas: Calorías, Proteínas, Carbohidratos y Grasas]
    end

    subgraph Catálogo_Alimentos ["2. Gestión de Alimentos (Alimento)"]
        C{¿Alimento existe en Catálogo?}
        C -->|Sí| D[Seleccionar Alimento Básico]
        C -->|No| E[Crear Alimento Personalizado]
        E -->|Ingresar Calorías y Macros| F[Guardar en Catálogo]
        F --> D
    end

    subgraph Consumo ["3. Registro de Comida (RegistroComida)"]
        D --> G[Crear RegistroComida]
        G --> H[Calcular Calorías y Macros Totales de la Porción]
    end

    subgraph Resumen_Diario ["4. Resumen Diario & Máquina de Estados (ResumenDiario)"]
        H --> I{¿Existe ResumenDiario de hoy?}
        I -->|No| J[Crear ResumenDiario]
        I -->|Sí| K[Acumular a ResumenDiario Existente]
        J --> K
        
        K --> L[Estado: En Progreso]
        L --> M{Evaluación: ¿Excede Meta de Calorías, Proteínas, Carbohidratos o Grasas?}
        M -->|No| N[Estado: Dentro De Meta]
        M -->|Sí| O[Estado: Excedido]
        O -->|Dispara| P[Notificación de Alerta]
        
        N -->|Usuario cierra el día| Q[Estado Cerrado]
        O -->|Usuario cierra el día| Q
    end

    subgraph Vistas ["5. Opciones del Usuario"]
        R[Ver Dashboard del Día Actual]
        S[Consultar Historial y Promedios]
        N -.-> R
        O -.-> R
        Q -.-> S
    end
```

**Diagrama Componentes**
```mermaid
flowchart TB
    subgraph FrontendWeb ["Contenedor: Frontend (React + Vite)"]
        UI["FitTrack.Web\n(React, Tailwind v4, Recharts)"]
    end

    subgraph WebAPI ["Contenedor: Web API (.NET)"]

        subgraph Core ["Capa Core (Fundación Transversal)"]
            CA["1. Control de acceso"]
            GP["2. Gestión de permisos"]
            MD["3. Manejador de documentos"]
            N["4. Notificaciones"]
            RA["5. Reportes con agregación"]
            AUD["6. Auditoría"]
        end

        subgraph ModuloNegocio ["Capa de Negocio"]
            GN["7. Gestor Nutricional\n(FitTrack)"]
        end

    end

    DB[("Base de Datos Persistente\n(SQL / EF Core)")]

    %% El frontend llama a la API por HTTP (Bearer token)
    UI -->|"HTTP REST / Bearer token\npuerto 5173 → API 5262"| CA
    UI -->|"HTTP REST"| GP
    UI -->|"HTTP REST"| MD
    UI -->|"HTTP REST"| GN

    %% Relaciones del Módulo hacia el Core (Dependencia en un solo sentido)
    GN -->|"Consulta usuario activo mediante IControlAcceso"| CA
    GN -->|"Dispara alertas calóricas mediante INotificaciones"| N
    GN -->|"Registra cierre de día y cambios mediante IAuditoria"| AUD
    GN -->|"Solicita dashboard y resumen histórico mediante IReportes"| RA

    %% Persistencia (Base de Datos fuera del contenedor)
    CA -->|"Guarda usuarios y hashes de clave"| DB
    GP -->|"Guarda solicitudes de permisos"| DB
    MD -->|"Guarda metadatos de archivos"| DB
    N -->|"Guarda historial de alertas"| DB
    RA -->|"Lee métricas agrupadas"| DB
    AUD -->|"Guarda trazas de auditoría inmutables"| DB
    GN -->|"Guarda perfiles, alimentos, registros y resúmenes diarios"| DB
```

**Diagrama Entidad-Relación**
```mermaid
erDiagram
    Usuario {
        int Id PK
        varchar Correo "Siempre en minusculas, unico"
        varchar ContrasenaHash "Nunca la clave real"
        boolean Activo
        int Rol "Enum: Estandar o Administrador"
        datetime FechaCreacion
        int IntentosFallidos
        datetime BloqueadoHasta "Nulo si no esta bloqueado"
    }

    PerfilUsuario {
        int Id PK
        int UsuarioId FK "Unico: un perfil por usuario"
        int Edad
        float Peso "libras"
        float Altura "pulgadas"
        int Sexo "Enum"
        int NivelActividad "Enum"
        int Objetivo "Enum: Deficit, Mantenimiento o Superavit"
        int CaloriasMeta
        float ProteinaMeta
        float CarbohidratosMeta
        float GrasasMeta
    }

    Alimento {
        int Id PK
        varchar Nombre
        float CantidadCalorias "Base 100g"
        float CantidadProteina "Base 100g"
        float CantidadCarbohidratos "Base 100g"
        float CantidadGrasas "Base 100g"
        int UsuarioCreadorId "Nulo si es basico; Id del usuario creador"
    }

    ResumenDiario {
        int Id PK
        int UsuarioId FK
        date Fecha
        float CaloriasAcumuladas
        float ProteinasAcumuladas
        float CarbohidratosAcumulados
        float GrasasAcumuladas
        int EstadoActual "Enum: EnProgreso, DentroDeMeta, Excedido o Cerrado"
    }

    RegistroComida {
        int Id PK
        int ResumenDiarioId FK
        int AlimentoId FK
        float Gramos
        float Calorias
        float Proteinas
        float Carbohidratos
        float Grasas
    }

    Documento {
        int Id PK
        varchar Nombre "Nombre original del archivo"
        varchar Tipo "Content type"
        bigint Tamano "Bytes"
        datetime Fecha
        int UsuarioId FK "Dueño del documento"
        varchar NombreGuardado "Nombre GUID en disco"
        boolean Eliminado "Borrado lógico"
    }

    %% Relaciones
    Usuario ||--o| PerfilUsuario : "tiene"
    Usuario ||--o{ ResumenDiario : "tiene"
    Usuario ||--o{ Documento : "sube"
    ResumenDiario ||--o{ RegistroComida : "contiene"
    Alimento ||--o{ RegistroComida : "se registra en"
```

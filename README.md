# eVote360 Pro

Plataforma web para la gestión integral de procesos electorales. El sistema está pensado para administrar ciudadanos, usuarios, partidos políticos, alianzas, puestos electivos, elecciones y votación, con control de acceso por roles y validaciones de seguridad para garantizar integridad y confidencialidad del proceso electoral.

## Descripción general

eVote360 Pro permite:

- Registrar y administrar ciudadanos habilitados para votar.
- Gestionar usuarios del sistema por roles como administrador, dirigente y elector.
- Administrar partidos políticos, alianzas y candidatos.
- Configurar puestos electivos y asignaciones de candidatos.
- Crear y controlar elecciones activas e históricas.
- Validar identidad mediante OCR de la cédula y verificación de datos.
- Ejecutar el flujo de votación con restricciones por elección y por elector.
- Mantener trazabilidad del proceso mediante historial y auditoría.

La solución está construida con ASP.NET Core MVC, Entity Framework Core, SQL Server y Tailwind CSS.

## Arquitectura

El proyecto sigue una separación por capas:

- Domain: entidades, enums e interfaces del dominio.
- Application: servicios, contratos y view models.
- Persistence: acceso a datos, DbContext, repositorios y migraciones.
- Shared: servicios transversales como seguridad, OCR y email.
- Web: aplicación web MVC, autenticación y vistas.

## Requisitos

Antes de iniciar, asegúrate de tener instalado:

- .NET SDK 9.0
- Node.js y pnpm
- SQL Server local o accesible por conexión remota
- Git

## Clonar el proyecto

```bash
git clone https://github.com/gabrielmarte-dev/evote360-pro.git
cd evote360-pro
```

## Configuración

1. Ajusta la cadena de conexión en `Web/appsettings.json` si tu SQL Server no usa la configuración por defecto.
2. Instala las dependencias de frontend:

```bash
cd Web
pnpm install
```

3. Restaura las dependencias de .NET:

```bash
dotnet restore
```

## Base de datos

La aplicación crea y migra la base de datos al arrancar. Si necesitas aplicarla manualmente, puedes usar:

```bash
dotnet ef database update --project Persistence --startup-project Web
```

Al iniciar la aplicación, el sistema siembra usuarios iniciales por defecto:

- Usuario administrador: `admin`
- Contraseña: `111111`
- Usuario dirigente: `dirigente`
- Contraseña: `111111`

## Ejecutar la aplicación

Desde la raíz del proyecto:

```bash
dotnet run --project Web/Web.csproj
```

La aplicación queda disponible en la URL por defecto de ASP.NET Core, normalmente:

```text
https://localhost:5001
```

o:

```text
http://localhost:5000
```

## Compilar proyecto

```bash
dotnet build evote360-pro.slnx
```

## Estructura principal

```text
Application/
Domain/
Persistence/
Shared/
Web/
```

- `Application`: lógica de negocio, DTOs y servicios de aplicación.
- `Domain`: entidades y reglas del negocio.
- `Persistence`: configuración de EF Core, repositorios y migraciones.
- `Shared`: servicios compartidos de seguridad, correo y OCR.
- `Web`: controladores, vistas y configuración MVC.
- `docs`: documentación técnica del proyecto.

## Uso por roles

### Administrador

Puede gestionar:

- ciudadanos
- usuarios
- partidos políticos
- puestos electivos
- elecciones
- dashboard del sistema

### Dirigente

Puede administrar:

- candidatos
- alianzas políticas
- asignaciones de candidatos
- gestión de su organización política

### Elector

Puede:

- autenticarse en la plataforma
- validar su identidad
- consultar elecciones disponibles
- emitir su voto de forma segura

## Seguridad

El proyecto implementa autenticación por cookies y control de acceso por roles mediante ASP.NET Core Identity-style patterns con autorización basada en claims y roles del usuario.

## Consideraciones importantes

- La base de datos debe estar disponible antes de ejecutar la aplicación.
- El proyecto usa Tailwind, por lo que si cambias estilos en `Web/Styles`, debes reconstruir el CSS con pnpm.
- Algunas funcionalidades de OCR y correo requieren la configuración correcta en `Web/appsettings.json`..

## Licencia

Este proyecto está bajo la licencia MIT. Consulta el archivo [LICENSE](LICENSE) para más detalles.
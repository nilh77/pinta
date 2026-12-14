# Pinta — Entorno de producción en Railway

Producción es Pinta con clientes reales: pagos reales con Stripe live, emails reales con Resend y datos que no se borran nunca. El código es el mismo que en Demo; solo cambia la configuración.

**Un solo entorno hasta tener ingresos** (decisión de 2026-11-30). Railway cobra por los recursos de cada servicio, así que un segundo entorno costaría lo mismo que el primero. Por eso el entorno de Railway que servía la Demo pasa a ser producción: se conservan `api` y `web` con sus dominios, se sustituyen `Postgres` y `minio` por servicios **nuevos y vacíos** (los de la Demo tienen cuentas con la contraseña de demo) y cambian las variables. La Demo pública desaparece; para enseñar y probar queda el entorno local con Aspire. Cuando haya ingresos, se crea un entorno de staging duplicando el de producción en Railway (Environments › New › Duplicate) con Stripe en modo test.

| | Demo (local, o staging futuro) | Producción |
| --- | --- | --- |
| Dominio | `localhost` | `olapinta.pt` y `www.olapinta.pt` |
| `ASPNETCORE_ENVIRONMENT` | `Demo` | `Production` |
| Datos | Demo sembrada y «Restablecer datos de demo» | Catálogo base, los admins de `Bootstrap__Admins` y nada más; sin restablecimiento |
| Stripe | Modo test (`sk_test_…`) | Modo live (`sk_live_…`) |
| Email | Mailtrap (buzón de pruebas) | Resend, con remitente `ola@olapinta.pt` |
| Copias de seguridad | No hacen falta | Diarias (abajo) |

## Qué hace la API en `Production`

`docs/architecture.md`, «Entornos»:

- Aplica las migraciones de todos los módulos al arrancar. Hay **una sola réplica** de la API: no se debe escalar a varias.
- Si el catálogo está vacío, crea el **catálogo base** para que la web funcione desde el primer minuto. Los precios reales se cargan después con «Importar catálogo» (A1.9).
- Crea las cuentas de admin de `Bootstrap__Admins` que aún no existan, **sin contraseña**. Cada socio la crea en `https://olapinta.pt/pt/recuperar` («¿Olvidaste tu contraseña?»): le llega un enlace válido 2 horas. Así ninguna contraseña pasa por variables ni por el chat.
- Nunca siembra datos de demo. `POST /api/admin/demo/reset` responde 404.

## Servicios

El mismo entorno de Railway que servía la Demo (`docs/deploy-railway.md`), con estos cambios:

| Servicio | Cambio |
| --- | --- |
| `Postgres` | **Nuevo y vacío**: se crea uno nuevo con la plantilla de Railway y se borra el de la Demo cuando producción funcione. Copias de seguridad: abajo |
| `minio` | **Nuevo** (`minio-prod`), con los ajustes y variables de `docs/deploy-railway.md`: raíz `/deploy/minio`, región `europe-west4`, volumen nuevo en `/data`, dominio público al puerto 9000 y `MINIO_ROOT_USER`, `MINIO_ROOT_PASSWORD` (nuevas), `MINIO_BROWSER=off`, `PORT=9000` (sin ella falla el healthcheck) y `RAILWAY_RUN_UID=0` (sin ella no puede escribir en el volumen). El de la Demo se borra después |
| `api` | Se conserva; variables de abajo; rama `main` |
| `web` | Se conserva, con `olapinta.pt` y `www.olapinta.pt`; `API_URL` sin cambios |

Ajustes de cada servicio (Dockerfile, healthcheck, watch paths, región `europe-west4`): la tabla de `docs/deploy-railway.md`.

## Variables de `api`

Los valores secretos los pega un socio en Railway; nunca van al repositorio ni al chat.

| Variable | Valor |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `PORT` | `8080` |
| `ConnectionStrings__pinta` | La de `Postgres` de este entorno (misma forma que en Demo) |
| `ConnectionStrings__minio` | La de `minio` de este entorno |
| `Storage__PublicEndpoint` | `https://${{minio.RAILWAY_PUBLIC_DOMAIN}}` |
| `Web__BaseUrl` | `https://olapinta.pt` |
| `Bootstrap__Admins__0__Name` y `Bootstrap__Admins__0__Email` | Nombre y email del primer socio: **dos variables**; sin la de email la cuenta no se crea y «¿Olvidaste tu contraseña?» no envía nada |
| `Bootstrap__Admins__1__Name` / `__Email` | Nombre y email del segundo socio |
| `Email__Provider` | `ResendApi` |
| `Email__ResendApi__ApiKey` | API key de Resend con permiso de envío |
| `Email__From` | `Pinta <ola@olapinta.pt>` |
| `Stripe__SecretKey` | `sk_live_…` |
| `Stripe__PublishableKey` | `pk_live_…` |
| `Stripe__WebhookSecret` | `whsec_…` del webhook live (paso 6) |
| `Push__PublicKey`, `Push__PrivateKey`, `Push__Subject` | Un par VAPID **nuevo**, distinto del de Demo |
| `Authentication__Google__ClientId` / `ClientSecret` | Opcional: sin ellas, no aparece «Entrar con Google» |

`Seed__DemoPassword` no existe en producción.

Opcional, recomendado cuando se haya comprobado (SEC-06): `ForwardedHeaders__KnownNetworks` con la red privada de Railway en CIDR (la dirección de la que llegan las peticiones de `web` a `api`, visible en los logs de la API). Con ella, la API solo acepta `X-Forwarded-*` de esa red. Sin ella acepta cualquier origen, lo que es seguro mientras la API no tenga dominio público.

## Pasos

0. **Antes de tocar nada:** en la Demo, Admin › Ajustes › «Exportar catálogo», y guardar el archivo. Es lo único de la Demo que pasa a producción.
1. **Resend.** En Resend: Domains › Add domain `olapinta.pt`, y copiar los registros que pide (SPF, DKIM y DMARC) en Cloudflare › DNS, con el proxy **desactivado** (nube gris). Esperar a «Verified» y crear la API key.
2. **Stripe live.** Completar la activación de la cuenta en el Dashboard (datos de la empresa e IBAN) y copiar las claves live. Activar MB WAY y Multibanco en Settings › Payment methods.
3. **Railway.** Crear los servicios nuevos `Postgres` y `minio` de la tabla y cambiar las variables de `api` (las de abajo; quitar `Seed__DemoPassword`). Redesplegar `api` (espera a `/alive`) y después `web`. En los logs de la API debe aparecer que crea el catálogo base y los admins de `Bootstrap__Admins`, no los datos de demo.
4. **Limpieza.** Cuando producción funcione: borrar los `Postgres` y `minio` antiguos de la Demo (con sus volúmenes), el webhook de Stripe en modo test que apuntaba a `olapinta.pt` y el buzón de Mailtrap si ya no se usa. Los dominios no cambian.
5. **Cuentas.** Cada socio entra en `https://olapinta.pt/pt/recuperar`, pone su email y crea su contraseña con el enlace que le llega. Al entrar por primera vez configura la verificación en dos pasos con una app de autenticación y guarda sus 10 códigos de recuperación fuera del ordenador (SEC-08); sin ella el área admin no abre.
6. **Webhook de Stripe live.** Developers › Webhooks (modo live) › endpoint `https://olapinta.pt/api/webhooks/stripe`, con los mismos eventos que en Demo. Copiar su `whsec_` a `Stripe__WebhookSecret`.
7. **Precios reales.** Admin › Ajustes › «Importar catálogo» con el archivo exportado de la Demo. Después, en Admin › Precios, revisar los datos de la empresa (nombre, NIF y morada), que salen en los justificantes y en el pie.
8. **Textos legales.** Desde 2026-11-30, `web/src/content/legal/index.ts` lleva un borrador de Termos, Privacidade y Cookies en pt, es y en (contacto `ola@olapinta.pt`, RAL: CACCL Lisboa, garantía legal, retención de 2 años). El asesor de los socios lo revisa y los cambios se pegan ahí. La morada y el NIPC no van en los textos: los toma el pie de Admin › Precios › Empresa, así que basta con rellenarlos allí cuando existan.
9. **Comprobar** (abajo).

## Analítica de visitas (Umami)

Para saber cuánta gente entra en la web: páginas vistas, visitantes por día, país, dispositivo y desde dónde llegan. Umami no usa cookies ni guarda la IP, así que la política de cookies sigue sin pedir consentimiento. Sus datos van en **su propia base**, no en la de Pinta. Es opcional: sin las dos variables de `web`, no se carga ningún script.

1. **Servicio.** En el entorno de producción: + New › Template › **Umami**. La plantilla crea el servicio `umami` y su propio Postgres. Región `europe-west4`.
2. **Dominio.** En `umami` › Settings › Networking, un dominio propio `stats.olapinta.pt`: un CNAME en Cloudflare › DNS con el proxy **desactivado** (nube gris). Un dominio propio lo bloquean menos los bloqueadores de anuncios que `*.up.railway.app`.
3. **Cuenta.** Entrar en `https://stats.olapinta.pt` con `admin` / `umami` y **cambiar la contraseña en el acto** (Settings › Profile). Crear un usuario por socio si hace falta.
4. **Sitio.** Settings › Websites › Add website: nombre `Pinta`, dominio `olapinta.pt`. Copiar su **Website ID**.
5. **Variables de `web`.** `UMAMI_SCRIPT_URL` = `https://stats.olapinta.pt/script.js` y `UMAMI_WEBSITE_ID` = el ID del paso 4. Next.js las fija al compilar (como `API_URL`), así que hay que **redesplegar `web`**.
6. **Comprobar.** Abrir `https://olapinta.pt/pt` y ver la visita en el panel de Umami (Realtime). Abrir después `https://olapinta.pt/pt/restablecer?token=prueba` y `https://olapinta.pt/pt/valorar/prueba`: en Realtime deben salir como `/pt/restablecer` y `/pt/valorar/[token]`, sin el token. Si salen con él, o no sale ninguna visita, la versión de Umami no admite el envío manual y hay que actualizarla antes de seguir.
7. **No contarse a uno mismo.** En cada navegador de los socios, en la consola de `olapinta.pt`: `localStorage.setItem("umami.disabled", "1")`.

Qué se envía: solo la ruta de la página, sin parámetros, con el token de `/valorar/{token}` sustituido y los IDs agrupados (`/pt/mis-trabajos/[id]`), además del referente externo (`web/src/components/analytics.tsx`). Los textos de Privacidad y Cookies ya lo explican.

## Copias de seguridad

- **Railway:** en el servicio `Postgres` de producción, pestaña Backups, activar las copias automáticas diarias (según el plan de Railway) y comprobar que aparece la primera.
- **Copia propia, semanal:** con la Railway CLI enlazada al entorno de producción, `railway connect Postgres` abre `psql`. Para un volcado, `pg_dump` con la URL pública temporal de la base (TCP Proxy) y una versión de `pg_dump` igual o mayor que la del servidor (17). Guardar el archivo cifrado fuera de Railway y borrarlo de la máquina local.
- **MinIO también:** las fotos y documentos no están en la base. En el servicio `minio`, pestaña Backups, activar las copias del volumen `/data` con la misma frecuencia. Una copia de la base sin la de los archivos deja trabajos con fotos rotas, y al revés.
- **Restaurar** se prueba una vez antes de abrir: restaurar **las dos copias juntas** en un entorno vacío y abrir la web contra él. Las claves de sesión viajan en la base: tras restaurar por un incidente, cambiar la contraseña de los admins para cerrar las sesiones abiertas.

## Comprobar

- `https://olapinta.pt/pt` abre a 390 y a 1440 px; el pie muestra los datos de la empresa y el enlace al Livro de Reclamações.
- El simulador de Admin › Precios da los mismos importes que en la Demo para las mismas estancias (los precios se importaron bien).
- Un trabajo real pequeño de principio a fin: solicitud, revisión, pago de la señal con una tarjeta real, aceptación del pintor, protocolo, fin, pago del resto, valoración. Después, reembolsar los pagos desde el detalle del trabajo.
- Los emails llegan a buzones reales, no a Mailtrap, y no van a spam (SPF y DKIM en verde en Resend).
- Un ticket de soporte de prueba llega a Admin › Tickets.
- **Política de seguridad del contenido (SEC-11):** la web manda la CSP en modo solo informe. Con la consola del navegador abierta, recorrer cotizar, pagar con Stripe, subir fotos y ver documentos; si no aparecen avisos `Content-Security-Policy`, cambiar en `web/next.config.ts` la cabecera `Content-Security-Policy-Report-Only` por `Content-Security-Policy` y desplegar.

## Fuera de esta guía

- **Facturación certificada por la AT:** los justificantes de Pinta no son facturas. Hasta integrar un programa certificado (InvoiceXpress, Moloni…), las facturas se emiten a mano en ese programa.
- **Textos legales:** los redactan los socios con su asesor; aquí solo se publican.

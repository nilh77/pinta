# Pinta — Entorno de producción en Railway

Producción es Pinta con clientes reales: pagos reales con Stripe live, emails reales con Resend y datos que no se borran nunca. Corre en Railway junto al entorno **Demo** (`docs/deploy-railway.md`), con servicios, base de datos y secretos propios. El código es el mismo, solo cambia la configuración.

| | Demo | Producción |
| --- | --- | --- |
| Dominio | `demo.olapinta.pt` | `olapinta.pt` y `www.olapinta.pt` |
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

Un **entorno nuevo** en el mismo proyecto de Railway (Project › Environments › New environment, `production-live`), o un proyecto aparte, con:

| Servicio | Igual que en Demo, salvo |
| --- | --- |
| `Postgres` | Base nueva y vacía. Activar las copias de seguridad (abajo) |
| `minio` | Volumen nuevo; credenciales nuevas |
| `api` | Variables de abajo; rama `main` |
| `web` | `API_URL` apuntando a la `api` de este entorno; dominios `olapinta.pt` y `www.olapinta.pt` |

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
| `Bootstrap__Admins__0__Name` / `__Email` | Nombre y email del primer socio |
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

1. **Resend.** En Resend: Domains › Add domain `olapinta.pt`, y copiar los registros que pide (SPF, DKIM y DMARC) en Cloudflare › DNS, con el proxy **desactivado** (nube gris). Esperar a «Verified» y crear la API key.
2. **Stripe live.** Completar la activación de la cuenta en el Dashboard (datos de la empresa e IBAN) y copiar las claves live. Activar MB WAY y Multibanco en Settings › Payment methods.
3. **Railway.** Crear el entorno y los servicios de la tabla, con las variables. Desplegar primero `api` (espera a `/alive`) y después `web`.
4. **Dominios.**
   - Mover la Demo a `demo.olapinta.pt`: en su servicio `web`, añadir ese dominio, crear el CNAME en Cloudflare y cambiar su `Web__BaseUrl`. En su webhook de Stripe (test), cambiar la URL a `https://demo.olapinta.pt/api/webhooks/stripe`.
   - Quitar `olapinta.pt` y `www` del `web` de Demo y añadirlos al `web` de producción; actualizar los CNAME en Cloudflare con lo que muestre Railway.
5. **Cuentas.** Cada socio entra en `https://olapinta.pt/pt/recuperar`, pone su email y crea su contraseña con el enlace que le llega. Al entrar por primera vez configura la verificación en dos pasos con una app de autenticación y guarda sus 10 códigos de recuperación fuera del ordenador (SEC-08); sin ella el área admin no abre.
6. **Webhook de Stripe live.** Developers › Webhooks (modo live) › endpoint `https://olapinta.pt/api/webhooks/stripe`, con los mismos eventos que en Demo. Copiar su `whsec_` a `Stripe__WebhookSecret`.
7. **Precios reales.** Admin › Ajustes › «Importar catálogo» con el archivo exportado de la Demo. Después, en Admin › Precios, revisar los datos de la empresa (nombre, NIF y morada), que salen en los justificantes y en el pie.
8. **Textos legales.** Desde 2026-11-30, `web/src/content/legal/index.ts` lleva un borrador de Termos, Privacidade y Cookies en pt, es y en (contacto `ola@olapinta.pt`, RAL: CACCL Lisboa, garantía legal, retención de 2 años). El asesor de los socios lo revisa y los cambios se pegan ahí. La morada y el NIPC no van en los textos: los toma el pie de Admin › Precios › Empresa, así que basta con rellenarlos allí cuando existan.
9. **Comprobar** (abajo).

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

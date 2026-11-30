# Pinta — Fase 5.3: Modelo de Datos

> Fuente: documento 5.3 del PRD de Pinta (https://claude.ai/artifact/2kit1XZofSVHccZArkik82). Si este archivo y el documento difieren, manda el documento.

La base de datos es un único PostgreSQL con un esquema por módulo y sin claves foráneas entre esquemas. La pieza central es el trabajo, que tiene varias versiones de cotización, cada una con una copia congelada de los precios del momento.

## Convenciones

Los nombres de tablas y columnas de los diagramas son descriptivos en español; en el código y la base de datos se escribirán en inglés.

| Tema | Convención |
| --- | --- |
| Identificadores | UUID v7 (ordenables por fecha). Los códigos visibles como PT-2026-0142 son un campo aparte |
| Dinero | `numeric(12,2)` en la base de datos, `decimal` en C#. Nunca `float` |
| Fechas | `timestamptz` en UTC; conversión a la hora de Lisboa en la interfaz |
| Textos traducibles del catálogo | `jsonb` con `{pt, es, en}` |
| Catálogo | No se borra: se desactiva con `activo = false`, porque las cotizaciones antiguas lo siguen referenciando |
| Auditoría | `creado_en`, `actualizado_en`, `actualizado_por` en todas las tablas |
| Entre módulos | Referencias solo por ID, sin claves foráneas entre esquemas; integridad garantizada por el código |
| Datos sensibles | IBAN del pintor cifrado con Data Protection de ASP.NET Core; nunca se devuelve completo |
| Estados y tipos | Texto con restricción `CHECK` de valores permitidos |

## Precios y cotización

Un trabajo tiene varias versiones de cotización: la estimación del cliente, la revisada por el admin, la que sale de la visita técnica y la recotización si expira. Cada versión guarda en `snapshot_precios` la configuración completa del momento, así que cambiar tarifas nunca altera un precio ya confirmado. Las líneas punteadas son referencias entre módulos.

```mermaid
erDiagram
  TRABAJO ||--o{ COTIZACION : versiones
  COTIZACION ||--|{ ESTANCIA : incluye
  COTIZACION ||--o{ LINEA_EXTRA : incluye
  ESTANCIA }o..|| TIPO_ESTANCIA : tipo
  ESTANCIA }o..|| TIPO_PINTURA : pintura
  ESTANCIA }o..o| TIPO_SUPERFICIE : superficie
  LINEA_EXTRA }o..o| PARTIDA_EXTRA : catalogo
  COTIZACION {
    uuid id PK
    uuid trabajo_id FK
    int version
    text origen
    jsonb snapshot_precios
    numeric total
    numeric margen
    numeric ajuste_manual
    text motivo_ajuste
    date valida_hasta
  }
  ESTANCIA {
    uuid id PK
    uuid cotizacion_id FK
    text nombre
    text modo
    text talla
    numeric largo
    numeric ancho
    numeric alto
    bool paredes_abcd
    bool techo
    bool danos
  }
  LINEA_EXTRA {
    uuid id PK
    uuid cotizacion_id FK
    text descripcion
    numeric precio_cliente
    numeric pago_pintor
  }
  TIPO_ESTANCIA {
    uuid id PK
    jsonb nombre
    jsonb medidas_sml
    uuid pintura_sugerida_id
  }
  TIPO_PINTURA {
    uuid id PK
    jsonb nombre
    numeric precio_litro
    numeric rendimiento
    int manos
    text uso
  }
  TIPO_SUPERFICIE {
    uuid id PK
    jsonb nombre
    numeric tarifa_cliente
    numeric tarifa_pintor
    numeric factor
  }
  PARTIDA_EXTRA {
    uuid id PK
    jsonb nombre
    numeric precio_cliente
    numeric pago_pintor
  }
```

**Otras tablas del módulo Precios:**

| Tabla | Contenido |
| --- | --- |
| Modificador | Grupo (ocupación), clave, nombre traducible, factor |
| Configuración global | Una fila: mínimo, máximo, umbral Premium, rango mostrado, % señal, validez, desperdicio, IVA, precio de visita y si es descontable, plazo de revisión, política de cancelación, margen mínimo, visibilidad del teléfono |
| Zona de cobertura | Prefijo de código postal (4 dígitos), concelho, activo |

La superficie suelta es una estancia con `modo = superficie` y un tipo de superficie. El borrador del cliente no se guarda en la base de datos hasta que envía la solicitud: vive en su dispositivo.

## Trabajos, pintores, archivos e identidad

El trabajo guarda su estado actual y un historial de cada cambio. La asignación es una tabla aparte porque un pintor puede rechazarla y el trabajo se ofrece a otro.

```mermaid
erDiagram
  USUARIO ||..o{ TRABAJO : cliente
  TRABAJO ||--o{ HISTORIAL_ESTADO : registra
  TRABAJO ||--o| ACTIVIDAD_TRABAJO : ultima_actividad
  TRABAJO ||--o{ ASIGNACION : ofrece
  TRABAJO ||--o{ VISITA_TECNICA : puede_tener
  TRABAJO ||..o{ ARCHIVO : fotos_y_videos
  PINTOR ||--o{ ASIGNACION : recibe
  PINTOR ||--o{ DOCUMENTO_PINTOR : tiene
  USUARIO ||..o| PINTOR : acceso
  TRABAJO {
    uuid id PK
    text codigo
    uuid cliente_id
    text estado
    text direccion
    text codigo_postal
    text concelho
    daterange fecha_preferida
    date fecha_programada
    uuid pintor_id
    bool premium
    bool requiere_visita
    text nif_factura
    text empresa_factura
    uuid cotizacion_vigente_id
  }
  ACTIVIDAD_TRABAJO {
    uuid trabajo_id PK
    timestamptz ultima_actividad
  }
  HISTORIAL_ESTADO {
    uuid id PK
    uuid trabajo_id FK
    text de
    text a
    uuid usuario_id
    text motivo
    timestamptz fecha
  }
  ASIGNACION {
    uuid id PK
    uuid trabajo_id FK
    uuid pintor_id FK
    text estado
    date fecha_programada
    numeric pago_pintor
    timestamptz ofrecida_en
    timestamptz respondida_en
    text motivo_rechazo
  }
  VISITA_TECNICA {
    uuid id PK
    uuid trabajo_id FK
    uuid asignado_a
    timestamptz fecha
    text observaciones
    timestamptz enviada_en
  }
  ARCHIVO {
    uuid id PK
    uuid trabajo_id
    uuid estancia_id
    text contexto
    text tipo
    text clave_storage
    text sha256
    bool confirmado
  }
  PINTOR {
    uuid id PK
    uuid usuario_id
    text nombre
    text nif
    text telefono
    text_array especialidades
    text_array zonas
    bytea iban_cifrado
    bool activo
  }
  DOCUMENTO_PINTOR {
    uuid id PK
    uuid pintor_id FK
    text tipo
    uuid archivo_id
    date caduca_en
  }
  USUARIO {
    uuid id PK
    text email
    bool email_confirmado
    text email_nuevo
    bool doble_factor
    text nombre
    text telefono
    text idioma
    text rol
  }
```

- **Usuario** es el usuario de ASP.NET Core Identity, ampliado con nombre, teléfono e idioma. Las tablas internas de Identity (roles, logins externos, tokens) no se muestran. Desde 2026-11-30 (SEC-08): `email_nuevo` (`new_email`) guarda el email pedido en un cambio hasta que se confirma desde ese buzón, y `doble_factor` es el `two_factor_enabled` de Identity; la clave TOTP y los códigos de recuperación que quedan van en `identity.user_tokens`.
- **Archivo.contexto** distingue fotos del cliente, de la visita técnica y del resultado final.
- **Trabajo.estado** solo cambia a través de la máquina de estados, que escribe cada cambio en el historial.
- **Actividad del trabajo** guarda cuándo se hizo algo por última vez con el trabajo, para ordenar la lista del admin (A3.1). Cuenta como actividad un cambio de estado, una oferta o la respuesta del pintor, una incidencia, las fotos de avance, el borrador de precio guardado, una pregunta del cliente y los pagos que cambian el estado. Va en una tabla aparte para que esas escrituras no choquen con el control de concurrencia del trabajo.

## Pagos, finanzas y notificaciones

Cada cobro (señal, resto o visita) es un pago separado ligado a su Payment Intent de Stripe. Los eventos de Stripe se guardan con su propio ID como clave primaria, así que un webhook repetido se detecta y se ignora.

```mermaid
erDiagram
  TRABAJO ||..o{ PAGO : cobros
  PAGO ||--o{ REEMBOLSO : puede_tener
  TRABAJO ||..o{ PAGO_PINTOR : genera
  CIERRE_MENSUAL ||--o{ COSTE_OPERACION : incluye
  PAGO {
    uuid id PK
    uuid trabajo_id
    text tipo
    numeric importe
    text estado
    text metodo
    text stripe_payment_intent
    text multibanco_entidad
    text multibanco_referencia
    timestamptz multibanco_vence
    text error
    text numero_justificante
    timestamptz pagado_en
  }
  REEMBOLSO {
    uuid id PK
    uuid pago_id FK
    numeric importe
    text motivo
    text stripe_refund_id
  }
  EVENTO_STRIPE {
    text id PK
    text tipo
    jsonb payload
    timestamptz procesado_en
  }
  PAGO_PINTOR {
    uuid id PK
    uuid pintor_id
    uuid trabajo_id
    numeric importe
    text estado
    text referencia
    timestamptz pagado_en
  }
  COSTE_OPERACION {
    uuid id PK
    date fecha
    text categoria
    text descripcion
    numeric importe
    uuid cierre_id FK
  }
  CIERRE_MENSUAL {
    uuid id PK
    date periodo
    numeric margen_bruto
    numeric costes
    numeric beneficio
    numeric por_socio
    timestamptz cerrado_en
  }
  TRABAJO {
    uuid id PK
  }
```

- **Pago.tipo:** señal, resto o visita técnica. **Pago.metodo:** tarjeta, MB WAY o Multibanco. **Pago.estado:** pendiente, requiere acción (Multibanco a la espera), pagado, fallido, cancelado, reembolsado (total o parcial). **Pago.numero_justificante:** `SIM-AAAA-NNNN`, se asigna al pagarse; el PDF se genera al pedirlo a partir de los datos guardados.
- **Visita técnica:** en H6b el informe del pintor guarda observaciones y fecha de envío; las medidas van al borrador de cotización de origen `site_visit` y las fotos son archivos con contexto `site_visit`. Las partidas extra libres que propone llevan `precio_por_fijar` hasta que el admin les pone precio.
- **Pago al pintor:** uno por trabajo cerrado (único por `trabajo_id`), por el importe de la asignación aceptada, `pendiente` hasta que el admin lo marca `pagado` con referencia (H7).
- **Trabajo.fecha_programada:** en H5 la fija el admin al pasar a «Programado»; la política de reembolso cuenta los días hasta ella.
- **Documento pintor.tipo**: `identification` (Cartão de Cidadão o pasaporte), `insurance`, `activity`, `tax_clearance` (certidão de não dívida de Finanças), `social_security_clearance` (certidão de não dívida de Segurança Social), `contract`, `other`.
- **Coste de operación.categoría** usa la lista cerrada del acuerdo de socios: infraestructura, comisiones de pago (incluidas las de Stripe), facturación y contabilista, seguro, marketing.
- **Cifras del mes (H7):** un trabajo cuenta en el mes en que se cerró (Lisboa): ingreso = subtotal sin IVA de su versión confirmada; material de esa versión; pago al pintor = el importe del pago al pintor si existe. Una cancelación con señal retenida cuenta en su mes como ingreso sin IVA, sin material ni pintor. Margen bruto = ingresos − material − pintores; beneficio = margen − costes; cada socio = beneficio ÷ 2 (redondeo a céntimos alejándose de cero).
- **Cierre mensual:** el reparto 50/50 se calcula en vivo, pero al cerrar un mes queda congelado. Un coste registrado tarde no cambia lo ya repartido.
- **Notificaciones** tiene tres tablas:
  - el registro de emails enviados: destinatario, plantilla, idioma, estado y fecha;
  - desde 2026-11-17, los **avisos**: `notifications.notifications`, con `id`, `usuario_id`, `tipo` (`NotificationKind`), `audiencia` (cliente, pintor o admin: a qué área lleva), `trabajo_id`, `codigo_trabajo`, `datos` jsonb para el texto (nombre, importe, motivo…), `creado_en` y `leido_en`. Los leídos se borran a los 90 días;
  - las **suscripciones push**: `notifications.push_subscriptions`, con `id`, `usuario_id`, `endpoint` (único), `p256dh`, `auth`, `user_agent` y `creado_en`. Una por dispositivo y navegador, y se borra cuando el servicio de push la da por caducada.

  Referencian usuario y trabajo por id, sin claves foráneas entre esquemas.

## Estados del trabajo y transiciones

Esta tabla es la especificación de la máquina de estados: cualquier transición que no aparezca aquí la rechaza el código. El diagrama del flujo está en [Fase 2: Motor de Cotización](https://claude.ai/artifact/FjcgXBnGyGm9cN3jpSG14R).

| De | A | Quién | Condición o efecto |
| --- | --- | --- | --- |
| (nuevo) | Pendiente de email | Cliente | Envía la solicitud sin email confirmado |
| (nuevo) o Pendiente de email | En revisión | Cliente / sistema | Email confirmado; empieza el plazo de 2 días laborables |
| En revisión | Visita técnica | Admin | Asigna visita a un pintor o al socio, con fecha |
| Visita técnica | En revisión | Pintor / socio | Envía medidas reales, fotos y observaciones |
| En revisión | Precio confirmado | Admin | Crea la versión confirmada; empieza la validez de 15 días |
| En revisión | Rechazado | Admin | Motivo obligatorio; email al cliente |
| Precio confirmado | Señal pagada | Sistema | Webhook de Stripe con pago correcto |
| Precio confirmado | Expirado | Sistema | Pasa la validez sin pago (tarea diaria) |
| Expirado | En revisión | Cliente | Pide recotización; se crea una nueva versión |
| Señal pagada | Programado | Admin / Pintor | Pintor asignado y aceptado, fecha fijada: el pintor al aceptar la oferta, o el admin a mano con fecha |
| Programado | En curso | Pintor | Marca el inicio del trabajo |
| En curso | Finalizado | Pintor | Al menos una foto del resultado; se pide el resto al cliente |
| Finalizado | Cerrado | Sistema | Webhook de Stripe con el resto pagado; se genera el pago al pintor |
| Cualquiera antes de En curso | Cancelado | Cliente / admin | Reembolso de la señal según la política: 100% hasta 7 días antes, 50% después |

Cada transición escribe una fila en el historial (quién, cuándo, motivo) y publica un evento interno que dispara emails y pagos.

## Soporte

Esquema `support` (módulo Support, T1.1–A6.1):

- `support.tickets`: `id`, `user_id` (referencia a Identity, sin FK), `role` (`client` o `painter` al enviarlo), `status` (`open`, `closed`), `page` (≤500), `user_agent` (≤500), `screenshot_file_id` (Media, sin FK), `created_at`, `updated_at`, `closed_at`. Índices por `status, created_at` y por `user_id, created_at` (límite diario).
- `support.ticket_messages`: `id`, `ticket_id` (FK), `author_id`, `from_staff` (bool), `text` (≤2000), `created_at`. El primer mensaje es la descripción del usuario.

## Archivos confirmados

Al confirmar una subida propia (fotos del pintor, documentos, protocolo, capturas de soporte), el servidor copia el archivo a `sealed/…`, una clave que ninguna URL de subida cubre, borra el original y guarda su SHA-256 en `media.files.sha256` (SEC-03). Así nadie puede sustituir el contenido con la URL de subida mientras siga vigente, y el hash permite comprobar después que es el mismo. Un archivo del protocolo solo cuenta para una de sus dos firmas.

## Valoraciones

`jobs.reviews` (C5.9): una fila por trabajo cerrado con pintor, creada al cerrarse. Guarda `job_id` (único), `painter_id`, `client_id`, `token` (aleatorio de 32 bytes en base64url, único), `created_at`, y al valorar `rating` (1–5), `comment` (≤500) y `submitted_at`. La moderación guarda `comment_hidden_at` y `comment_hidden_by`. La media de un pintor cuenta todas las notas, también las de comentarios ocultos.

## Protocolo de trabajo y entrega

`jobs.job_protocols` guarda un PDF por trabajo, asociado al pintor que aceptó la oferta. El original se genera junto con la aceptación y permanece fijo. La recepción guarda el usuario, su nombre en ese momento, la fecha y los identificadores de los archivos cuando hay entrega por la app. Los archivos se guardan en Media con el contexto privado `signed_protocol`. La primera recepción queda registrada y un reintento de la misma operación devuelve el registro existente. La firma de inicio (P2.3) se guarda igual en `start_received_at`, `start_received_by_user_id`, `start_received_by` y `start_file_ids` (`uuid[]`, vacío por defecto); las columnas sin prefijo son la de entrega.

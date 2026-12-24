# Arquitectura Dual-Portal: Comunicación Bidireccional Cliente–Asesor en Webchat

## 1. Contexto y Planteamiento del Problema
En implementaciones convencionales de chatbots transaccionales sobre **WhatsApp Business API**, el enrutamiento de notificaciones hacia un operador humano se resuelve de forma nativa mediante el número telefónico del asesor: cuando un cliente sube un comprobante de pago o solicita escalamiento, el bot envía una plantilla o mensaje saliente directo al WhatsApp del administrador.

Sin embargo, al desplegar el ecosistema exclusivamente en el canal **Webchat** (sin acceso a líneas de WhatsApp Business ni pasarelas SMS), surge una limitación estructural de la plataforma:
1. **Aislamiento de sesiones:** En Webchat, cada visitante es una sesión anónima vinculada a las *cookies* o al almacenamiento local de su navegador. No posee un identificador universal persistente como un número de teléfono.
2. **Ausencia de canal de notificación saliente:** Sin WhatsApp, el bot no tiene un destino externo donde "empujar" (*push*) alertas en tiempo real cuando ocurre un evento crítico (como la recepción de un comprobante o una solicitud de atención humana), obligando al asesor a recargar manualmente la bandeja de entrada del panel administrativo para enterarse de las solicitudes.

---

## 2. El Hallazgo Arquitectónico: Emulación Multicanal mediante Doble Portal Web
Para superar esta restricción sin depender de servicios externos ni cambiar de canal, diseñé una arquitectura desacoplada basada en **dos interfaces web independientes** (`cliente.html` y `admin.html`) que comparten la misma instancia del motor conversacional de **LucidBot**, pero operan bajo roles, parámetros de inicialización y ciclos de vida diferenciados.

Esta solución convierte el widget de Webchat en un **bus de mensajería en tiempo real** capaz de comunicar dos sesiones de navegador distintas entre sí a través de la API REST interna de LucidBot.

---

## 3. Componentes de la Solución

### A. Portal Cliente (`docs/portals/cliente.html`)
* **Propósito:** Interfaz pública orientada al usuario final interesado en consultar precios o simular compras de criptomonedas (`BTC` / `ETH`) en pesos colombianos (`COP`).
* **Inicialización:** Carga el script estándar del Webchat de LucidBot sin parámetros de privilegio, disparando el flujo **`Bienvenida`** y conectando con el agente de inteligencia artificial **BitA**.
* **Ciclo de sesión:** Diseñado para ejecutarse en una sesión de navegador independiente (por ejemplo, ventana privada/incógnito durante pruebas multiusuario) para garantizar que LucidBot le asigne un `Contact ID` propio, totalmente aislado del administrador.

### B. Portal Administrador (`docs/portals/admin.html`)
* **Propósito:** Consola operativa dedicada al asesor o agente humano, diseñada para recibir alertas estructuradas en tiempo real (nuevos comprobantes pendientes de revisión y escalamientos de clientes que requieren atención personalizada).
* **Mecanismo de Vinculación (`?ref=admin`):** El script embebido en `admin.html` incorpora un parámetro de referencia personalizado (`ref=admin`) en la inicialización del Webchat. Este parámetro intercepta el arranque normal del bot y redirige la sesión hacia un flujo exclusivo de registro administrativo.

---

## 4. Flujo Técnico de Ejecución (Paso a Paso)

### Fase 1: Registro Dinámico de la Sesión del Administrador
1. El asesor abre `admin.html` en su navegador principal.
2. LucidBot detecta el parámetro `ref=admin` en la carga del widget y ejecuta el flujo de vinculación administrativa en lugar del saludo comercial.
3. El sistema captura el identificador único de contacto asignado a esa sesión (`{{user_id}}`) y lo escribe en un **Campo de Bot (Variable Global)** denominado **`{{IdAdminActivo}}`**.
4. El widget confirma visualmente en pantalla: *"Consola de Administrador vinculada"* junto con el `ID` registrado, dejando la sesión en escucha activa.
5. **Ventaja clave:** Al almacenarse en un *Campo de Bot* (y no en un campo de contacto individual), el valor de `{{IdAdminActivo}}` queda disponible de forma global para **todos** los clientes que interactúen simultáneamente con el bot.

### Fase 2: Disparo de Eventos desde el Portal Cliente
1. Un comprador ingresa a `cliente.html` (en una sesión distinta), realiza su consulta/cotización con **BitA** y llega a uno de dos puntos críticos:
   * **Evento A (Validación de pago):** Sube una imagen como comprobante de transferencia en el flujo `EnviarComprobante`.
   * **Evento B (Escalamiento humano):** Solicita hablar con un asesor en lenguaje natural o nota de voz, activando la herramienta `TranferenciaHumano`.
2. Antes de pausar el bot o cerrar la etapa, el flujo del cliente recolecta todas las variables de contexto de la operación (`NombreCliente`, `CedulaCliente`, `CorreoCliente`, `Criptomoneda`, `CantidadCripto`, `TotalCOP`, `UrlComprobante` o motivo de consulta).

### Fase 3: Enrutamiento Vía API REST (`send_content`)
1. El flujo ejecuta un bloque de **Solicitud Externa (`External Request`)** apuntando directamente al *endpoint* oficial de mensajería de LucidBot, interpolando dinámicamente la variable global del administrador:
   ```text
   POST https://lucidbot.co{{IdAdminActivo}}/send_content
   ```
2. La petición se autentica mediante cabeceras HTTP (`X-ACCESS-TOKEN` y `Content-Type: application/json`) y envía un *payload* JSON estructurado con el resumen completo del caso y el enlace al comprobante (cuando aplica).
3. En milisegundos, LucidBot procesa la petición e inyecta el mensaje directamente dentro de la ventana de chat abierta en **`admin.html`**, notificando al asesor sin necesidad de WhatsApp ni recargas manuales.

### Fase 4: Intervención Humana y Continuidad
* En el caso de **comprobantes**, el asesor visualiza los datos y la evidencia en `admin.html`, verifica el pago y mueve la tarjeta en el **Pipeline** de `Comprobante enviado` a `Comprobante verificado`, lo que dispara automáticamente la confirmación al cliente y el registro sin duplicados en **Google Sheets**.
* En el caso de **escalamiento humano**, el flujo ejecuta la acción *Transferir conversación a humano* (pausando las respuestas automáticas de **BitA** para ese cliente), permitiendo que el asesor responda directamente desde la **Bandeja de entrada** hacia `cliente.html` sin interferencias del bot.

---

## 5. Diagrama de Secuencia entre Portales

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Asesor (admin.html)
    participant LB as Motor LucidBot + API
    participant Bot as Agente IA (BitA)
    actor Client as Cliente (cliente.html)

    Admin->>LB: Abre admin.html (?ref=admin)
    LB->>LB: Guarda {{user_id}} en Campo Global {{IdAdminActivo}}
    LB-->>Admin: Confirma "Consola de Administrador vinculada"

    Client->>LB: Abre cliente.html y envía mensaje / audio
    LB->>Bot: Procesa intención y contexto
    Bot-->>Client: Cotiza en COP y recolecta datos / comprobante

    Client->>LB: Sube comprobante o pide asesor humano
    LB->>LB: POST /api/contacts/{{IdAdminActivo}}/send_content
    LB-->>Admin: Notificación en tiempo real con datos y evidencia
    LB-->>Client: Confirma recepción / transferencia y pausa bot
```

---

## 6. Impacto y Beneficios de la Implementación
* **Cero dependencia de canales externos:** Replicó al 100% la experiencia operativa de notificación a un asesor de WhatsApp utilizando únicamente navegadores web estándar y GitHub Pages.
* **Desacoplamiento total:** Si el asesor cambia de equipo o abre una nueva sesión en `admin.html`, el sistema actualiza automáticamente `{{IdAdminActivo}}` sin tener que modificar flujos ni código fuente.
* **Trazabilidad completa:** El asesor recibe en un único mensaje estructurado toda la información recolectada por **BitA**, eliminando reprocesos y pérdida de contexto durante la transferencia.

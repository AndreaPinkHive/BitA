# Integraciones de APIs Externas e Internas (`apis.md`)

Este documento detalla todas las integraciones basadas en **Solicitudes Externas (*External Requests* / REST APIs)** implementadas en **BitA**, abarcando tanto las APIs públicas del ecosistema financiero y utilidades de normalización como la API REST interna de **LucidBot** utilizada para la orquestación multicanal en tiempo real entre `cliente.html` y `admin.html`.

---

## 1. Resumen General de APIs Integradas

| # | Proveedor / API | Método | Propósito Técnico | Flujos donde se consume |
| :--- | :--- | :--- | :--- | :--- |
| **1** | **CoinGecko API** | `GET` | Consulta en tiempo real del precio unitario de `BTC` y `ETH` en `usd`, `cop` o `eur`. | `ConsultaPrecios` |
| **2** | **LucidBot Utility (`upper_case`)** | `POST` / `GET` | Normalización del código de moneda de minúsculas (`usd`) a mayúsculas (`USD`). | `ConsultaPrecios` |
| **3** | **CurrencyFreaks API** | `GET` | Conversión en tiempo real de tasas de cambio (`USD` / `EUR`) hacia pesos colombianos (`COP`). | `ConvertirCompraCOP` |
| **4** | **LucidBot REST API (`/send_content`)** | `POST` | Envío de notificaciones JSON estructuradas, botones interactivos y subflujos en vivo hacia `admin.html`. | `RegistroComprobanteEnviado`, `ConfirmacionComprobanteVerificado`, `TransferirHumano` |
| **5** | **LucidBot REST API (CRM / Flujos)** | `POST` | Actualización de estado/etapa en Pipeline y ejecución remota del cierre sobre el contacto del cliente. | `AprobarComprobanteAdmin` |

---

## 2. APIs Financieras y Normalización de Divisas

Para garantizar cotizaciones reales sin valores estáticos ni invenciones, el sistema encadena dos APIs financieras junto con una utilidad de transformación de texto para compatibilizar sus contratos de datos:

### A. Consulta de Precios en Tiempo Real — `CoinGecko API`
* **Flujo y bloque:** `ConsultaPrecios` ➡️ `ApiPrecios`
* **Método y Endpoint:**
  ```http
  GET https://coingecko.com{{TipoMoneda}}
  ```
* **Requisito técnico:** CoinGecko exige que el parámetro `vs_currencies` se envíe estrictamente en **minúsculas** (`usd`, `cop`, `eur`), razón por la cual los botones del flujo `Divisa` capturan inicialmente el código en minúsculas.
* **Mapeo de respuesta JSON:**
  * `bitcoin.{{TipoMoneda}}` ➡️ **`{{PrecioBTC}}`**
  * `ethereum.{{TipoMoneda}}` ➡️ **`{{PrecioETH}}`**

### B. Normalización de Divisa — `LucidBot Utility (upper_case)`
* **Flujo y bloque:** `ConsultaPrecios` ➡️ `MostrarPrecios`
* **Propósito:** Transformar el valor de **`{{TipoMoneda}}`** de minúsculas (`usd`, `cop`, `eur`) a **mayúsculas** (`USD`, `COP`, `EUR`).
* **Justificación técnica:** Garantiza tanto una presentación visual profesional al usuario como el cumplimiento estricto del contrato de la API **CurrencyFreaks**, la cual requiere códigos ISO de moneda en mayúsculas.

### C. Conversión de Divisas a Pesos Colombianos — `CurrencyFreaks API`
* **Flujo y bloque:** `ConvertirCompraCOP` ➡️ `ConvertirACop`
* **Método y Endpoint:**
  ```http
  GET https://currencyfreaks.com{{TipoMoneda}}
  ```
* **Optimización Condicional:** Antes de invocar esta API, el bloque condicional **`Conversion`** evalúa si `{{TipoMoneda}}` es `COP`. Si el usuario ya cotizó en pesos colombianos, omite la llamada externa y liquida directamente; si cotizó en `USD` o `EUR`, consulta la tasa vigente hacia `COP` (`{{TasaCop}}`) y calcula el total final (`{{CantidadCripto}} * {{TasaCop}}` ➡️ **`{{TotalCompra}}`**).

---

## 3. API REST Interna de LucidBot (Comunicación Dual-Portal y Orquestación)

Ante la ausencia de WhatsApp Business para enviar alertas salientes en entorno de pruebas, se utilizó la API oficial de **LucidBot** (`https://panel.lucidbot.co/api/`) para comunicar en tiempo real la sesión del comprador (`cliente.html`) con la sesión activa del asesor (`admin.html`, almacenada en la variable global **`{{IdAdminActivo}}`**).

### Configuración Común de Peticiones
* **Cabeceras HTTP (*Headers*):**
  ```http
  X-ACCESS-TOKEN: <LUCIDBOT_API_TOKEN>
  Content-Type: application/json
  Accept: application/json
  ```

### A. Notificación de Nuevo Comprobante + Botón de Aprobación (`RegistroComprobanteEnviado`)
* **Bloque:** `CambiarEstadoEnviado`
* **Endpoint:**
  ```http
  POST https://lucidbot.co{{IdAdminActivo}}/send_content
  ```
* **Payload JSON (`omnichannel`):** Envía el resumen completo de la transacción al administrador, almacena el ID del comprador en `IdClientePendiente` y dispara en la consola del asesor el paso `NotificacionAdmin` (`1798068080902`) con el botón interactivo **`APROBAR`**:
  ```json
  {
    "messages": [
      {
        "message": {
          "text": "Nuevo comprobante recibido:\nNombre: {{full_name}}\nCédula: {{CedulaUsuario}}\nCorreo: {{email}}\nCripto: {{TipoCripto}}\nValor Unitario: {{TasaCop}}\nCantidad: {{CantidadCripto}}\nTotal: {{TotalCompra}} COP\nComprobante: {{Comprobante}}\nID Cliente: {{user_id}}"
        }
      }
    ],
    "actions": [
      {
        "action": "set_field_value",
        "field_name": "IdClientePendiente",
        "value": "{{user_id}}"
      },
      {
        "action": "send_flow",
        "flow_id": 1798068080902
      }
    ],
    "channel": "omnichannel"
  }
  ```

### B. Aprobación Remota desde Consola Admin (`AprobarComprobanteAdmin`)
* **Bloque:** `ActualizarEstado`
* **Propósito:** Cuando el asesor presiona **`APROBAR`** en `admin.html`, ejecuta una petición `POST` autenticada contra la API REST de LucidBot sobre el contacto del comprador (`{{IdClientePendiente}}`) para actualizar la etapa en el Pipeline (`ComprobanteVerificado`) y disparar en su sesión el flujo de cierre **`ConfirmacionComprobanteVerificado`** (encargado de registrar en Google Sheets sin duplicados y notificar al cliente).

### C. Notificación de Cierre Verificado al Administrador (`ConfirmacionComprobanteVerificado`)
* **Bloque:** `NotificarConfirmacionAdmin`
* **Endpoint:**
  ```http
  POST https://lucidbot.co{{IdAdminActivo}}/send_content
  ```
* **Payload JSON (`omnichannel`):** Garantiza que, incluso cuando el administrador arrastra manualmente la tarjeta en el tablero Kanban del Pipeline (sin presionar el botón `APROBAR`), su consola web reciba la confirmación de verificación, se limpie `IdClientePendiente` y se ejecute el cierre `ConfirmacionAdmin`:
  ```json
  {
    "messages": [
      {
        "message": {
          "text": "✅ Comprobante VERIFICADO:\nNombre: {{full_name}}\nCédula: {{CedulaUsuario}}\nCorreo: {{email}}\nCripto: {{TipoCripto}}\nCantidad: {{CantidadCripto}}\nTotal: {{TotalCompra}} COP\nID Cliente: {{user_id}}\nRegistrado en Google Sheets; ya no requiere aprobación."
        }
      }
    ],
    "actions": [
      {
        "action": "set_field_value",
        "field_name": "IdClientePendiente",
        "value": ""
      },
      {
        "action": "send_flow",
        "flow_id": <ID_PASO_ConfirmacionAdmin>
      }
    ],
    "channel": "omnichannel"
  }
  ```

### D. Notificación de Escalamiento a Asesor Humano (`TransferirHumano`)
* **Endpoint:**
  ```http
  POST https://lucidbot.co{{IdAdminActivo}}/send_content
  ```
* **Propósito:** Complementa la acción interna *Notificar a Administradores* enviando en tiempo real a `admin.html` la identidad del cliente, criptomoneda/cantidad en curso y el **`{{motivoTransferencia}}`** resumido por **BitA**, mientras pausa el bot en la sesión del comprador.

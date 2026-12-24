# Automatización CRM: Pipeline y Registro Idempotente en Google Sheets

Este documento detalla la configuración del tablero comercial (**Pipeline**), los mecanismos de transición de etapas (tanto mediante aprobación interactiva vía API como mediante arrastre manual en Kanban con **Desencadenadores**) y la integración con **Google Sheets** blindada contra registros duplicados.

---

## 1. Arquitectura del Pipeline (`ConfirmarComprobanteCompraCripto`)

Para gestionar el ciclo de vida de cada solicitud de compra y dar trazabilidad visual al equipo administrativo, se configuró el Pipeline **`ConfirmarComprobanteCompraCripto`** en **LucidBot** con dos etapas operativas:

| Etapa del Pipeline | Cómo se Activa | Datos Registrados en la Oportunidad | Estado Operativo |
| :--- | :--- | :--- | :--- |
| **1. `ComprobanteEnviado`** | Automáticamente desde el flujo **`RegistroComprobanteEnviado`** (`AbrirPipelineEnviado`) inmediatamente después de que el cliente adjunta la imagen del pago. | • Nombre y correo del cliente<br>• Criptomoneda (`BTC`/`ETH`) y cantidad<br>• Valor total liquidado en **`COP`**<br>• Enlace directo al comprobante (`{{Comprobante}}`) | Pendiente de validación humana |
| **2. `ComprobanteVerificado`** | **Vía Dual:**<br>1. Clic en **`APROBAR`** desde `admin.html` (`AprobarComprobanteAdmin`).<br>2. Arrastre manual de la tarjeta en el tablero Kanban del CRM. | • Actualización de etapa a `ComprobanteVerificado`<br>• Ejecución de cierre, notificación y persistencia en Sheets | Pago confirmado y auditado |

---

## 2. Sincronización Dual y Desencadenador de Pipeline

Uno de los puntos críticos del diseño es garantizar que el flujo de cierre (**`ConfirmacionComprobanteVerificado`**) se ejecute de forma consistente sin importar cómo el administrador apruebe la transacción:

### A. Aprobación desde Consola Web (`admin.html`)
* Al presionar el botón **`APROBAR`** en el mensaje interactivo de `admin.html`, el flujo **`AprobarComprobanteAdmin`** envía una petición `POST` autenticada contra la API REST de LucidBot sobre el contacto del comprador (`{{IdClientePendiente}}`), actualizando la oportunidad a **`ComprobanteVerificado`** y disparando **`ConfirmacionComprobanteVerificado`**.

### B. Arrastre Manual en el Tablero Kanban (`Herramientas > Desencadenadores`)
* Para soportar la gestión directa desde el tablero visual de CRM de LucidBot, se configuró el desencadenador **`OnComprobanteVerificado`** en **Herramientas > Desencadenadores**:
  * **Evento (*Cuando esto sucede*):** `Oportunidad/ticket movido a la etapa`
    * **Pipeline:** `ConfirmarComprobanteCompraCripto`
    * **Etapa destino:** `ComprobanteVerificado`
  * **Acción ejecutada:** `Iniciar Paso Externo` ➡️ **`ConfirmacionComprobanteVerificado`** (`1798065942696`).
* **Cierre en Consola Admin:** Al ejecutarse `ConfirmacionComprobanteVerificado`, el bloque **`NotificarConfirmacionAdmin`** envía una notificación JSON (`omnichannel`) a `admin.html` informando que el pago ya fue verificado, limpiando `IdClientePendiente` y ejecutando `ConfirmacionAdmin` para evitar aprobaciones redundantes.

---

## 3. Integración con Google Sheets y Control de Idempotencia

Para mantener un libro contable limpio y confiable de todas las operaciones aprobadas, se integró **Google Sheets** dentro del flujo **`ConfirmacionComprobanteVerificado`**, protegiendo la escritura mediante una bandera de control de estado por contacto.

### A. Candado Anti-Duplicados (`RegistradoSheets`)
Dado que existen dos vías posibles de verificación (botón `APROBAR` en consola o movimiento manual de tarjeta en Kanban) y que un administrador podría mover accidentalmente una tarjeta más de una vez, el flujo implementa un control estricto de idempotencia:

1. **Evaluación Previa (`ValidarSiExiste`):** El primer bloque del flujo evalúa la condición **`RegistradoSheets No Es si`**.
   * Si la variable está vacía o distinta de `si`, el flujo avanza hacia **`RegistrarGoogleSheet`**.
   * Si la variable ya contiene el valor `si`, la ejecución se detiene inmediatamente, impidiendo cualquier escritura duplicada en la hoja de cálculo.
2. **Marcado Post-Escritura (`ActualizarEstadoEnSheet`):** Únicamente cuando la acción **`RegistrarGoogleSheet`** devuelve estado **`Éxito`**, el flujo actualiza el campo de contacto **`RegistradoSheets = si`** antes de continuar con la actualización final del Pipeline (`EstadoConfirmado`) y las notificaciones a administrador y cliente.

### B. Estructura de Datos Registrados en Google Sheets
Cada fila aprobada persiste de manera estructurada los siguientes campos de la operación:

* **Identificación del comprador:** Nombre completo (`{{full_name}}`), Cédula (`{{CedulaUsuario}}`) y Correo electrónico (`{{email}}`).
* **Detalle de la operación:** Criptomoneda (`{{TipoCripto}}`), Cantidad fraccionada (`{{CantidadCripto}}`), Precio unitario en COP (`{{TasaCop}}`) y Total liquidado en COP (`{{TotalCompra}}`).
* **Respaldo y trazabilidad:** URL del comprobante adjunto (`{{Comprobante}}`) e identificador del contacto (`{{user_id}}`).
# Arquitectura de Flujos y Agente IA (`BitA`)

El ecosistema conversacional de **BitA** está diseñado bajo una **arquitectura modular de 15 flujos independientes** en **LucidBot**, orquestados dinámicamente por un agente de inteligencia artificial (`BitA`) y eventos del Pipeline. Separar cada responsabilidad en subflujos evita bloqueos, elimina bucles infinitos y facilita el mantenimiento y las pruebas aisladas.

---

## 1. Diagrama General de Flujos (End-to-End)

```mermaid
flowchart TD
    %% Administración
    Admin([Portal Admin: ?ref=admin]) --> VincularAdmin[VincularAdmin]
    VincularAdmin -->|Guarda IdAdminActivo| Global[(Variable Global: IdAdminActivo)]

    %% Entrada y Enrutamiento IA
    Cliente([Portal Cliente]) --> Bienvenida[Bienvenida]
    Bienvenida -->|Captura Nombre + last_input| BitA{{Agente IA: BitA}}

    %% Caminos desde IA
    BitA -->|Solo nombre / Explorar| SeleccionarCripto[SeleccionarCripto]
    BitA -->|Consulta de precios| ConsultaPrecios[ConsultaPrecios]
    BitA -->|Intención directa de compra| RecoleccionDatos[RecoleccionDatos]
    BitA -->|Solicitud de asesor| TransferirHumano[TransferirHumano]

    %% Rama Consulta de Precios
    SeleccionarCripto -->|Ver precios| ConsultaPrecios
    ConsultaPrecios --> Divisa[Divisa]
    Divisa -->|Desea comprar| RecoleccionDatos
    Divisa -->|Finalizar| Despedida[Despedida]

    %% Rama Compra y Cálculo
    SeleccionarCripto -->|Comprar| RecoleccionDatos
    RecoleccionDatos -->|Timeout inactividad| RecoleccionDatos
    RecoleccionDatos --> CalcularTotal[CalcularTotal]
    CalcularTotal --> ConvertirCompraCOP[ConvertirCompraCOP]
    ConvertirCompraCOP --> ConfirmarCompra[ConfirmarCompra]

    %% Rama Comprobante y Pipeline
    ConfirmarCompra --> EnviarComprobante[EnviarComprobante]
    EnviarComprobante -->|Timeout inactividad| EnviarComprobante
    EnviarComprobante --> RegistroComprobanteEnviado[RegistroComprobanteEnviado]
    RegistroComprobanteEnviado -->|API send_content| Admin
    RegistroComprobanteEnviado -->|Pipeline: Comprobante enviado| Pipeline[(Pipeline Validación)]

    %% Verificación y Cierre
    Pipeline -->|Cambio a: Comprobante verificado| AprobarComprobanteAdmin[AprobarComprobanteAdmin]
    AprobarComprobanteAdmin -->|Registro sin duplicados| Sheets[(Google Sheets)]
    AprobarComprobanteAdmin --> ConfirmacionComprobanteVerificado[ConfirmacionComprobanteVerificado]
    ConfirmacionComprobanteVerificado --> Despedida

    %% Escalamiento Humano
    TransferirHumano -->|API send_content + Pausa Bot| Admin
```

---

## 2. Agrupación Funcional de los 15 Flujos

| Módulo | Flujos Incluidos | Responsabilidad Principal |
| :--- | :--- | :--- |
| **1. Entrada y Orquestación IA** | `Bienvenida`, `VincularAdmin` | Saludo inicial, vinculación dinámica de la consola del administrador (`?ref=admin`) y enrutamiento inteligente mediante el agente **BitA**. |
| **2. Exploración y Cotización** | `SeleccionarCripto`, `ConsultaPrecios`, `Divisa` | Selección de activo (`BTC` / `ETH`), consulta de cotización vigente en tiempo real y conversión entre divisas (`COP`, `USD`, `EUR`). |
| **3. Compra y Cálculo Financiero** | `RecoleccionDatos`, `CalcularTotal`, `ConvertirCompraCOP`, `ConfirmarCompra` | Captura validada de datos personales y cantidades decimales, cálculo exacto en `COP`, recordatorios por inactividad y confirmación previa al pago. |
| **4. Comprobantes, Pipeline y Sheets** | `EnviarComprobante`, `RegistroComprobanteEnviado`, `AprobarComprobanteAdmin`, `ConfirmacionComprobanteVerificado` | Recepción de evidencia, notificación en vivo vía API (`send_content`) al admin, transición en Pipeline, escritura en Google Sheets y notificación al cliente. |
| **5. Escalamiento y Cierre** | `TransferirHumano`, `Despedida` | Transferencia a asesor humano con contexto y pausa automática del bot, y cierre cordial de sesiones. |

---

## 3. Detalle Individual de Flujos

### 3.1. Flujo `Bienvenida` (Punto de Entrada y Orquestación Inicial con IA)
* **Propósito:** Actuar como puerta de entrada del Portal Cliente (`cliente.html`), capturar el nombre inicial del usuario y delegar el control al agente de inteligencia artificial **BitA** (integrado con OpenAI) para encauzar al visitante hacia el flujo operativo de consulta o compra.
* **Funcionamiento y Bloques:**
  1. **`MensajeDeBienvenida` (Paso Inicial):** Presenta al asistente e invita al usuario a ingresar su nombre completo, manteniendo el bloque en estado *Esperando respuesta del usuario* para almacenar la entrada inicial.
  2. **`IniciarIA` (Integración con OpenAI):** Una vez guardados los datos, envía el mensaje del usuario (`{{last_input}}`) al agente **BitA** mediante la acción nativa de OpenAI en LucidBot (cuyo detalle de configuración y prompt se documenta en la guía de integraciones). Si el usuario únicamente proporciona su nombre o muestra dudas sobre cómo operar, la IA lo orienta directamente hacia el flujo de selección y compra; si expresa una intención específica (cotizar, comprar o solicitar un asesor), ejecuta la herramienta correspondiente.
  3. **`RespuestaIA`:** Renderiza dinámicamente la salida generada por el modelo (`{{RespuestaIA}}`) y cierra el subflujo de forma limpia sin generar bucles de retorno, dejando la sesión lista para continuar en el flujo enrutado por la IA.

![Flujo Bienvenida](../assets/flujo-bienvenida.png)

### 3.2. Flujo `VincularAdmin` (Registro Dinámico de Consola Administrativa)
* **Propósito:** Actuar como el flujo de entrada exclusivo del **Portal Administrador** (`admin.html`), capturando dinámicamente el identificador único de contacto (`Contact ID`) del asesor activo para habilitar las notificaciones en tiempo real sin depender de WhatsApp.
* **Mecanismo de Disparo (`Herramientas > Enlace de punto de entrada` — Punto de entrada `admin`):**
  * En LucidBot, dentro de **Herramientas > Enlace de punto de entrada**, se creó el punto de entrada **`admin`** configurado para disparar directamente el flujo **`VincularAdmin`**.
  * El código de incrustación en `docs/portals/admin.html` envía esa referencia (`admin`) al inicializar el widget de Webchat, interceptando el saludo comercial (`Bienvenida`) y ejecutando **`VincularAdmin`** de forma automática al abrir la consola administrativa.
* **Funcionamiento y Bloques:**
  1. **`ObtenerAdminActivo` (Paso Inicial — Acción):** Ejecuta la operación *Establecer Campo Personalizado*, tomando el identificador único de la sesión actual del navegador (**`{{user_id}}`**) y guardándolo en el **Campo de Bot (Variable Global)** llamado **`IdAdminActivo`**. Al tratarse de un campo global del bot (y no de un contacto individual), este ID queda accesible para cualquier flujo ejecutado por los clientes.
  2. **`VincularAdminActivo` (Confirmación Visual):** Envía un mensaje de confirmación en pantalla al asesor (*"Consola de Administrador vinculada"* junto con el `ID: {{user_id}}` registrado), verificando que la sesión quedó escuchando alertas de comprobantes y escalamientos humanos.

![Flujo VincularAdmin](../assets/flujo-vincular-admin.png)

### 3.3. Flujo `Divisa` (Selección de Moneda de Cotización)
* **Propósito:** Permitir al usuario elegir de forma guiada la moneda fiduciaria (`USD`, `COP` o `EUR`) en la que desea consultar el precio vigente de las criptomonedas, almacenando la selección para la consulta en tiempo real.
* **Funcionamiento y Bloques:**
  1. **`Opcion ConsultarPrecios` (Paso Inicial):** Saluda al usuario de manera personalizada usando **`{{full_name}}`** y despliega tres botones interactivos (`usd`, `cop` y `eur`). Mantiene la sesión en espera hasta que el usuario selecciona una opción y almacena el valor elegido en el campo de contacto **`TipoMoneda`**.
  2. **`RespuestaMoneda`:** Confirma la divisa seleccionada mediante interpolación dinámica (**`{{TipoMoneda}}`**) y ejecuta la acción **`Iniciar Paso Externo`** (`1797848600988`), redirigiendo automáticamente la conversación al flujo **`ConsultaPrecios`** para consultar la API de cotizaciones.

![Flujo Divisa](../assets/flujo-divisa.png)

### 3.4. Flujo `ConsultaPrecios` (Cotización en Tiempo Real y Normalización de Divisa)
* **Propósito:** Consultar el valor vigente de Bitcoin (`BTC`) y Ethereum (`ETH`) en tiempo real en la divisa elegida por el usuario, normalizar el formato de la moneda para etapas posteriores y presentar opciones interactivas de decisión.
* **Doble Integración de APIs / Utilidades:**
  1. **API de Cotizaciones (`CoinGecko`):** Se realiza una petición `GET` pasando el código de la divisa en **minúsculas** (`usd`, `cop`, `eur`), tal como lo exige la especificación de CoinGecko, extrayendo los valores hacia **`{{PrecioBTC}}`** y **`{{PrecioETH}}`**.
  2. **API de Utilidades de LucidBot (`upper_case`):** Antes de desplegar los resultados, el bloque ejecuta una segunda petición externa hacia la utilidad **`upper_case`** de LucidBot para transformar **`{{TipoMoneda}}`** a **mayúsculas** (`USD`, `COP`, `EUR`). Esta normalización garantiza tanto una presentación limpia al usuario como la compatibilidad estricta con la API de conversión de divisas **CurrencyFreaks** utilizada en los flujos posteriores para convertir cualquier operación a pesos colombianos (`COP`).
* **Funcionamiento y Bloques:**
  1. **`ApiPrecios` (Paso Inicial):** Informa al usuario que se está consultando el mercado y ejecuta la solicitud externa contra la API de **CoinGecko** en minúsculas.
  2. **`MostrarPrecios`:** Ejecuta la utilidad **`upper_case`** para normalizar **`{{TipoMoneda}}`** a mayúsculas y muestra en pantalla los valores actuales de **`{{PrecioBTC}}`** y **`{{PrecioETH}}`** en la divisa seleccionada.
  3. **`OpcionCompra`:** Despliega tres botones de navegación interactiva que enrutan mediante **`Iniciar Paso Externo`**:
     * **`COMPRAR` ➡️ `RedireccionCompra` (`1797896944162`):** Inicia el flujo **`RecoleccionDatos`**.
     * **`CAMBIAR DE MONEDA` ➡️ `RedireccionPrecios` (`1797846851771`):** Regresa al flujo **`Divisa`** para consultar otra moneda.
     * **`SALIR` ➡️ `Salir` (`1797923431712`):** Finaliza la sesión redirigiendo al flujo **`Despedida`**.

![Flujo ConsultaPrecios](../assets/flujo-consulta-precios.png)

### 3.5. Flujo `SeleccionarCripto` (Elección de Activo y Asignación de Precio Unitario)
* **Propósito:** Permitir al comprador elegir entre Bitcoin (`BITCOIN`) o Ethereum (`ETHEREUM`), presentar el resumen previo con el valor unitario vigente en la moneda elegida y unificar el precio unitario en una única variable base para los cálculos posteriores.
* **Funcionamiento y Bloques:**
  1. **`Seleccionar Cripto` (Paso Inicial):** Saluda al usuario con **`{{full_name}}`** y presenta dos botones interactivos (`BITCOIN` y `ETHEREUM`), almacenando la selección en el campo de contacto **`TipoCripto`** y bifurcando el flujo según la opción elegida:
     * **Rama `BITCOIN` ➡️ `RespuestaConsultaBitcoin`:** Muestra el resumen de pre-confirmación con **`{{TipoCripto}}`**, **`{{TipoMoneda}}`** y el precio unitario **`{{PrecioBTC}}`**. Ejecuta *Establecer Campo Personalizado* asignando **`{{PrecioBTC}}`** a la variable unificada **`PrecioCriptoSeleccionada`**, e incluye el botón **`Confirmar`** para avanzar al cálculo total.
     * **Rama `ETHEREUM` ➡️ `RespuestaConsultaEthereum`:** Muestra el resumen equivalente con **`{{PrecioETH}}`**, ejecuta *Establecer Campo Personalizado* asignando **`{{PrecioETH}}`** a **`PrecioCriptoSeleccionada`**, e incluye el botón **`Confirmar`** para avanzar al flujo de cálculo.
* **Ventaja de Diseño:** Al consolidar **`{{PrecioBTC}}`** o **`{{PrecioETH}}`** dentro de la variable común **`PrecioCriptoSeleccionada`**, los flujos siguientes (`CalcularTotal` y `ConvertirCompraCOP`) operan con una única fórmula genérica sin duplicar bloques por cada criptomoneda.

![Flujo SeleccionarCripto](../assets/flujo-seleccionar-cripto.png)


### 3.6. Flujo `RecoleccionDatos` (Captura de Datos Personales, Manejo de Inactividad y Validación)
* **Propósito:** Recolectar de forma guiada y secuencial los datos de identificación y contacto del comprador (`nombre`, `cédula` y `correo electrónico`), incorporar recordatorios automáticos por inactividad en cada campo sin generar bucles y permitir la verificación o corrección antes de convertir el total a pesos colombianos (`COP`).
* **Funcionamiento y Bloques:**
  1. **Captura Secuencial con Tolerancia a Inactividad:** Cada paso de captura cuenta con un temporizador de omisión automática (**`Skipped`**) conectado a un bloque dedicado de recordatorio que, además de enviar el aviso amable, habilita directamente la recepción del dato pendiente (*Esperando respuesta del usuario*) para retomar el hilo sin ciclos infinitos:
     * **`CapturarNombre` (Paso Inicial) ➡️ `TiempoEsperaNombre`:** Solicita el nombre completo del comprador y lo almacena en **`{{full_name}}`**. Si se cumple el tiempo de espera, **`TiempoEsperaNombre`** envía el recordatorio y captura directamente el nombre para continuar hacia la cédula.
     * **`capturarCedula` ➡️ `TiempoEsperaCedula`:** Solicita el documento de identidad y lo guarda en **`{{CedulaUsuario}}`**, contando con **`TiempoEsperaCedula`** como respaldo ante inactividad.
     * **`capturarCorreo` ➡️ `TiempoEsperaCorreo`:** Solicita el correo electrónico y lo almacena en **`{{email}}`**, respaldado por **`TiempoEsperaCorreo`** antes de pasar al resumen.
  2. **`ListarDatos` (Resumen y Confirmación):** Presenta al comprador un resumen consolidado con **`{{full_name}}`**, **`{{CedulaUsuario}}`** y **`{{email}}`**, ofreciendo dos acciones interactivas:
     * **`Confirmar` ➡️ `TransferirSiguientePaso`:** Ejecuta **`Iniciar Paso Externo`** (`1797931146237`) para avanzar hacia la conversión de moneda a `COP` y confirmación final.
     * **`Editar`:** Reconecta la salida directamente hacia **`CapturarNombre`** para permitir al usuario corregir sus datos desde el inicio.

![Flujo RecoleccionDatos](../assets/flujo-recoleccion-datos.png)

### 3.7. Flujo `CalcularTotal` (Captura de Cantidad Fraccionada y Cálculo Base)
* **Propósito:** Solicitar la cantidad de criptomoneda que el cliente desea adquirir (soportando tanto valores enteros como fraccionados/decimales) y calcular automáticamente el monto total en la divisa seleccionada antes de solicitar los datos personales del comprador.
* **Funcionamiento y Bloques:**
  1. **`ElegirCantidad` (Paso Inicial):** Pide al usuario ingresar la cantidad deseada de **`{{TipoCripto}}`**, manteniendo la sesión en espera (*Esperando respuesta del usuario*) y almacenando el valor numérico en el campo de contacto **`CantidadCripto`**.
  2. **`ResumenCompra`:**
     * Ejecuta la acción *Establecer Campo Personalizado* para calcular y guardar el monto total en **`TotalCompra`** mediante la expresión aritmética:
       ```text
       {{CantidadCripto}} * {{PrecioCriptoSeleccionada}}
       ```
     * Presenta un resumen transparente de la operación indicando la criptomoneda (**`{{TipoCripto}}`**), el valor unitario (**`{{PrecioCriptoSeleccionada}}`**), la cantidad (**`{{CantidadCripto}}`**), la divisa base (**`{{TipoMoneda}}`**) y el total calculado (**`{{TotalCompra}} {{TipoMoneda}}`**).
     * Despliega dos botones de decisión (**`Confirmar`** y **`Cancelar`**) para validar la intención antes de pasar a la recolección de datos o finalizar la sesión.

![Flujo CalcularTotal](../assets/flujo-calcular-total.png)

---

### 3.7. Flujo `RecoleccionDatos` (Captura de Datos Personales, Manejo de Inactividad y Validación)
* **Propósito:** Recolectar de forma guiada y secuencial los datos de identificación y contacto del comprador (`nombre`, `cédula` y `correo electrónico`), incorporar recordatorios automáticos por inactividad en cada campo sin generar bucles y permitir la verificación o corrección antes de convertir el total a pesos colombianos (`COP`).
* **Funcionamiento y Bloques:**
  1. **Captura Secuencial con Tolerancia a Inactividad:** Cada paso de captura cuenta con un temporizador de omisión automática (**`Skipped`**) conectado a un bloque dedicado de recordatorio que, además de enviar el aviso amable, habilita directamente la recepción del dato pendiente (*Esperando respuesta del usuario*) para retomar el hilo sin ciclos infinitos:
     * **`CapturarNombre` (Paso Inicial) ➡️ `TiempoEsperaNombre`:** Solicita el nombre completo del comprador y lo almacena en **`{{full_name}}`**. Si se cumple el tiempo de espera, **`TiempoEsperaNombre`** envía el recordatorio y captura directamente el nombre para continuar hacia la cédula.
     * **`capturarCedula` ➡️ `TiempoEsperaCedula`:** Solicita el documento de identidad y lo guarda en **`{{CedulaUsuario}}`**, contando con **`TiempoEsperaCedula`** como respaldo ante inactividad.
     * **`capturarCorreo` ➡️ `TiempoEsperaCorreo`:** Solicita el correo electrónico y lo almacena en **`{{email}}`**, respaldado por **`TiempoEsperaCorreo`** antes de pasar al resumen.
  2. **`ListarDatos` (Resumen y Confirmación):** Presenta al comprador un resumen consolidado con **`{{full_name}}`**, **`{{CedulaUsuario}}`** y **`{{email}}`**, ofreciendo dos acciones interactivas:
     * **`Confirmar` ➡️ `TransferirSiguientePaso`:** Ejecuta **`Iniciar Paso Externo`** (`1797931146237`) para avanzar hacia la conversión de moneda a `COP` y confirmación final.
     * **`Editar`:** Reconecta la salida directamente hacia **`CapturarNombre`** para permitir al usuario corregir sus datos desde el inicio.

![Flujo RecoleccionDatos](../assets/flujo-recoleccion-datos.png)

### 3.8. Flujo `ConvertirCompraCOP` (Conversión Condicional de Divisas a Pesos Colombianos)
* **Propósito:** Garantizar que toda operación de compra quede expresada y liquidada en pesos colombianos (`COP`), evitando llamadas innecesarias a APIs externas cuando el usuario ya cotizó directamente en `COP` y realizando la conversión en tiempo real mediante **CurrencyFreaks** cuando cotizó en `USD` o `EUR`.
* **Funcionamiento y Bloques:**
  1. **`Conversion` (Paso Inicial — Bloque Condicional):** Evalúa si la variable **`{{TipoMoneda}}`** es exactamente igual a **`COP`**, bifurcando el flujo en dos rutas optimizadas:
     * **Ruta Directa (`TipoMoneda Es COP`) ➡️ `MonedaCop`:** Como la cotización ya está en pesos colombianos, omite la consulta externa de cambio de divisa, asigna **`{{PrecioCriptoSeleccionada}}`** directamente a **`TasaCop`**, calcula **`TotalCompra`** (`{{CantidadCripto}} * {{PrecioCriptoSeleccionada}}`) y presenta el valor unitario y costo total en pesos.
     * **Ruta de Conversión (`USD` / `EUR`) ➡️ `ConvertirACop`:** Ejecuta una solicitud externa contra la API de **CurrencyFreaks** (usando el código de divisa previamente normalizado en mayúsculas con `upper_case`) para obtener la tasa de cambio vigente hacia `COP`, multiplica **`{{PrecioCriptoSeleccionada}} * {{TasaCop}}`** para actualizar **`TasaCop`**, recalcula **`TotalCompra`** (`{{CantidadCripto}} * {{TasaCop}}`) y muestra los montos finales en pesos.
  2. **`TransferirSiguienteFlujo`:** Ambas ramas convergen en este bloque, que ejecuta **`Iniciar Paso Externo`** (`1797968089438`) para redirigir al flujo **`ConfirmarCompra`**.

![Flujo ConvertirCompraCOP](../assets/flujo-convertir-compra-cop.png)

---

### 3.9. Flujo `ConfirmarCompra` (Resumen Integral en Pesos Colombianos `COP`)
* **Propósito:** Presentar al comprador la ficha completa y consolidada de su operación ya convertida a pesos colombianos (`COP`), integrando tanto los datos personales recolectados como el cálculo financiero definitivo antes de pasar al envío del comprobante de pago.
* **Funcionamiento y Bloques:**
  1. **`ConfirmacionDatosCompra` (Paso Inicial):** Despliega un resumen estructurado con los siguientes campos dinámicos:
     * **Identificación y contacto:** **`{{full_name}}`**, **`{{CedulaUsuario}}`** y **`{{email}}`**.
     * **Detalle financiero en COP:** **`{{TipoCripto}}`**, valor unitario convertido (**`{{TasaCop}}`**), cantidad fraccionada (**`{{CantidadCripto}}`**) y monto final a transferir (**`{{TotalCompra}}`**).
  2. **Opciones de Decisión:** Incluye dos botones interactivos que garantizan el control del usuario antes de proceder al pago:
     * **`Confirmar`:** Avanza hacia el flujo **`EnviarComprobante`** para adjuntar la evidencia de pago.
     * **`Editar Datos`:** Redirige nuevamente al flujo **`RecoleccionDatos`** en caso de que el cliente detecte algún error en su nombre, cédula o correo electrónico.

![Flujo ConfirmarCompra](../assets/flujo-confirmar-compra.png)

### 3.10. Flujo `EnviarComprobante` (Recepción de Evidencia de Pago y Recordatorio por Inactividad)
* **Propósito:** Solicitar al comprador la imagen o archivo del comprobante de transferencia bancaria, almacenar la URL del archivo adjunto y ofrecer un seguimiento amable y contextualizado en caso de demora, sin generar bucles de mensajes.
* **Funcionamiento y Bloques:**
  1. **`CargaComprobante` (Paso Inicial):** Invita al usuario a subir una imagen clara del comprobante de pago, manteniendo el bloque en estado *Esperando respuesta del usuario* para capturar la URL del archivo recibido y avanzar directamente hacia **`TransferirSiguientePaso`** cuando se guardan los datos.
  2. **`TiempoEsperaComprobante` (Respaldo ante Inactividad):** Conectado a la salida de omisión automática (**`Skipped`**) de `CargaComprobante`. Si transcurre el tiempo de espera sin recibir el archivo, envía un recordatorio personalizado con el nombre del cliente (**`{{full_name}}`**) y el monto exacto de la operación (**`{{TotalCompra}} COP`**), habilitando directamente la recepción del comprobante (*Esperando respuesta del usuario*) para converger también hacia **`TransferirSiguientePaso`** una vez adjuntado.
  3. **`TransferirSiguientePaso`:** Ejecuta **`Iniciar Paso Externo`** (`1798061787569`), enrutando el flujo hacia **`RegistroComprobanteEnviado`** para notificar al administrador y actualizar el Pipeline.

![Flujo EnviarComprobante](../assets/flujo-enviar-comprobante.png)

### 3.11. Flujo `RegistroComprobanteEnviado` (Pipeline Inicial, Alerta API al Administrador y Acuse al Cliente)
* **Propósito:** Registrar formalmente la solicitud en el Pipeline comercial tras la recepción del comprobante, disparar la notificación en tiempo real hacia el **Portal Administrador** (`admin.html`) mediante la API REST de LucidBot y confirmar al comprador que su pago entró en revisión.
* **Funcionamiento y Bloques:**
  1. **`AbrirPipelineEnviado` (Paso Inicial — Acción de Pipelines):** Ejecuta la operación *Agregar contacto al pipeline*, ubicando la oportunidad del comprador directamente en la etapa **`Comprobante enviado`** para habilitar su gestión visual y trazabilidad operativa.
  2. **`CambiarEstadoEnviado` (Solicitud de API Externa):** Realiza una petición `POST` autenticada (`X-ACCESS-TOKEN`) contra el *endpoint* interno de LucidBot (`https://lucidbot.co{{IdAdminActivo}}/send_content`), inyectando en tiempo real en la consola de `admin.html` el resumen de la operación (`{{full_name}}`, `{{CedulaUsuario}}`, `{{TipoCripto}}`, `{{CantidadCripto}}`, `{{TotalCompra}}`) junto con el enlace directo a la imagen del comprobante recibido.
  3. **`NotificacionUsuarioPendiente`:** Confirma al comprador mediante **`{{full_name}}`** que su comprobante fue recibido con éxito y se encuentra pendiente de validación humana, indicándole que mantenga la ventana abierta para recibir la confirmación definitiva.

![Flujo RegistroComprobanteEnviado](../assets/flujo-registro-comprobante-enviado.png)

### 3.12. Flujo `AprobarComprobanteAdmin` (Aprobación desde Consola Admin, Sincronización con Pipeline y Disparo de Cierre)
* **Propósito:** Ejecutar el flujo operativo que recibe el asesor en **`admin.html`** cuando llega un comprobante pendiente, permitiéndole aprobar el pago con un solo clic y disparar mediante API REST tanto la actualización de etapa en el **Pipeline** (`Comprobante verificado`) como la ejecución remota del flujo de cierre sobre el contacto del cliente.
* **Funcionamiento y Bloques:**
  1. **`NotificacionAdmin` (Paso Inicial — Tarjeta Interactiva):** Muestra al asesor en **`admin.html`** el aviso *"Nuevo comprobante pendiente de revisión para el cliente ID: `{{IdClientePendiente}}`"* acompañado del botón interactivo **`APROBAR`**. (Este flujo es inyectado directamente en la sesión del administrador mediante `send_flow` / `send_content` desde `RegistroComprobanteEnviado`, guardando previamente el ID del comprador en la variable global `IdClientePendiente`).
  2. **`ActualizarEstado` (Solicitud de API Externa — Orquestación Remota):** Al hacer clic en **`APROBAR`**, ejecuta una petición `POST` autenticada (`X-ACCESS-TOKEN`) contra la API REST de LucidBot apuntando al contacto del cliente (`{{IdClientePendiente}}`). Esta llamada actualiza el estado de la oportunidad en el **Pipeline** hacia **`Comprobante verificado`** y dispara en la sesión del comprador el flujo **`ConfirmacionComprobanteVerificado`** (encargado de registrar la transacción sin duplicados en **Google Sheets** y notificar al cliente).
  3. **`ConfirmacionAdmin`:** Confirma visualmente al asesor en **`admin.html`** que la aprobación se completó con éxito (*"Comprobante aprobado. Se actualizó el CRM, se guardó en Google Sheets y se notificó al cliente"*).

![Flujo AprobarComprobanteAdmin](../assets/flujo-aprobar-comprobante-admin.png)

### 3.13. Flujo `ConfirmacionComprobanteVerificado` (Control de Idempotencia, Registro en Google Sheets y Cierre al Cliente)
* **Propósito:** Ejecutar el cierre definitivo de la operación sobre el contacto del comprador una vez que el administrador aprueba el pago, garantizando que la transacción se registre **una única vez** en Google Sheets (sin duplicados), actualizando el estado en el Pipeline y notificando la confirmación final al cliente.
* **Funcionamiento y Bloques:**
  1. **`ValidarSiExiste` (Paso Inicial — Bloque Condicional de Idempotencia):** Evalúa la bandera de control **`{{RegistradoSheets}}`** (`RegistradoSheets No Es si`).
     * Si la operación **no** ha sido registrada previamente, avanza hacia **`RegistrarGoogleSheet`**.
     * Si el contacto ya posee el valor `si`, descarta la ejecución para impedir registros duplicados en la hoja de cálculo.
  2. **`RegistrarGoogleSheet` (Integración con Google Sheets):** Envía una nueva fila con los datos completos de la operación aprobada (`nombre`, `cédula`, `correo`, `criptomoneda`, `cantidad`, `total en COP` y `comprobante`) hacia la hoja de cálculo vinculada.
  3. **`ActualizarEstadoEnSheet`:** Tras confirmarse el envío exitoso (`Éxito`), ejecuta *Establecer Campo Personalizado* asignando el valor **`si`** a la variable **`RegistradoSheets`**, dejando blindada la operación frente a futuros reintentos o disparos accidentales.
  4. **`EstadoConfirmado` (Acción de Pipelines):** Mueve formalmente la tarjeta del contacto a la etapa **`Comprobante verificado`** dentro del CRM/Pipeline de LucidBot.
  5. **`Enviar mensaje #2` (Notificación Final al Comprador):** Envía al cliente en `cliente.html` la confirmación definitiva de su operación (*"Hola `{{full_name}}`, tu pago de `{{CantidadCripto}} {{TipoCripto}}` por valor de `{{TotalCompra}} COP` ha sido verificado con éxito. Gracias por tu compra"*).

![Flujo ConfirmacionComprobanteVerificado](../assets/flujo-confirmacion-comprobante-verificado.png)

### 3.14. Flujo `TransferirHumano` (Escalamiento a Asesor, Notificación Dual y Pausa del Bot)
* **Propósito:** Gestionar las solicitudes de atención personalizada activadas dinámicamente por el agente **BitA**, notificando tanto al panel interno de LucidBot como en tiempo real al **Portal Administrador** (`admin.html`) mediante API REST, preservando el contexto de la operación y pausando las respuestas automáticas del bot para evitar interferencias.
* **Funcionamiento y Bloques:**
  1. **`Acciones #1` (Paso Inicial — Notificación Interna):** Ejecuta la acción nativa *Notificar a Administradores* dentro de LucidBot con el resumen estructurado del caso (`{{full_name}}`, `{{TipoCripto}}`, `{{CantidadCripto}}` y `{{motivoTransferencia}}`).
  2. **`Acciones #1` (Solicitud de API Externa — Alerta en Tiempo Real a `admin.html`):** Realiza una petición `POST` autenticada contra la API REST de LucidBot hacia `{{IdAdminActivo}}` (cuya estructura de cabecera, *payload* JSON y configuración de variables se detalla en la guía de integraciones), inyectando la alerta de escalamiento directamente en la consola web del asesor activo.
  3. **`Enviar mensaje #1` (Confirmación y Pausa Automática del Bot):** Informa al comprador en `cliente.html` que su solicitud fue transferida con todo el historial recopilado y ejecuta la acción nativa *Transferir conversación a humano*, desactivando las respuestas automatizadas de **BitA** para que el asesor responda libremente desde la bandeja de entrada.

![Flujo TransferirHumano](../assets/flujo-transferir-humano.png)

### 3.15. Flujo `Despedida` (Cierre Cordial de Sesión)
* **Propósito:** Proveer un punto de salida unificado y cordial para cualquier ruta en la que el usuario decida finalizar la interacción (tras consultar cotizaciones, cancelar una operación o completar su solicitud), cerrando la conversación sin dejar bloques abiertos en espera.
* **Funcionamiento y Bloques:**
  1. **`Despedida` (Paso Inicial):** Envía un mensaje de cierre personalizado utilizando **`{{full_name}}`** (*"Muchas gracias `{{full_name}}` por haber usado este servicio. Hasta luego."*), finalizando limpiamente la ejecución del flujo.

![Flujo Despedida](../assets/flujo-despedida.png)

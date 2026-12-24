# ReceiptGenerator

## 1. Descripción

`ReceiptGenerator` es una herramienta auxiliar de BitA que permite
generar un comprobante de compra simulado a partir de los datos de una
operación.

La herramienta presenta los datos en una página web y permite descargar
la vista del comprobante como una imagen PNG. El archivo descargado
puede adjuntarse posteriormente en el flujo de BitA para simular el
envío de un comprobante por parte del usuario.

> **Importante:** el comprobante es únicamente un artefacto de
> demostración. No acredita una transferencia real, no tiene validez
> bancaria y no sustituye la revisión del administrador.

## 2. Arquitectura

La solución está dividida en dos proyectos independientes:

  -----------------------------------------------------------------------
  Proyecto                            Responsabilidad
  ----------------------------------- -----------------------------------
  `MockReceiptGenerator`              API que recibe el texto de la
                                      compra, extrae los campos esperados
                                      y comprueba que estén presentes.

  `ReceiptGenerator`                  Frontend que envía el texto a la
                                      API, muestra los datos recibidos y
                                      permite descargar el comprobante
                                      como PNG.
  -----------------------------------------------------------------------

El frontend consume la API mediante HTTP. No contiene la lógica de
extracción de datos ni realiza la validación del backend.

## 3. Flujo de funcionamiento

1.  El usuario copia el resumen de compra generado por BitA.
2.  Pega el texto en el campo de entrada de `ReceiptGenerator`.
3.  Selecciona **Generar comprobante**.
4.  El frontend envía el texto a la API `MockReceiptGenerator`.
5.  La API extrae los campos definidos y responde indicando si están
    presentes.
6.  Si la respuesta es válida, el frontend muestra los datos del
    comprobante.
7.  El usuario selecciona **Guardar comprobante**.
8.  El frontend utiliza `html2canvas` para capturar únicamente el área
    del comprobante y descargarla como archivo PNG.
9.  El usuario puede adjuntar ese archivo en la conversación de BitA.

## 4. Datos procesados

Actualmente, la API busca los siguientes campos en el texto recibido:

-   Nombre
-   Cédula
-   Correo electrónico
-   Criptomoneda
-   Valor unitario en pesos
-   Cantidad
-   Total a pagar en pesos

La validación actual comprueba que estos campos no estén vacíos. No
verifica la identidad del usuario, la exactitud de los valores, la
realización de una transferencia ni la recepción del dinero.

## 5. API

### Endpoint

`POST /api/receipts/preview`

En el entorno local utilizado durante el desarrollo:

`https://localhost:7189/api/receipts/preview`

### Solicitud

El endpoint recibe un objeto JSON con la propiedad `text`:

``` json
{
  "text": "Nombre: Andrea Amaya\nCédula: 1234567890\nCorreo electrónico: andrea@example.com\nCripto: Bitcoin\nValor Unitario en pesos: 156140722 COP\nCantidad: 0.005\nTotal a pagar en pesos: 780703.61 COP"
}
```

### Respuesta

La API devuelve los datos extraídos, el resultado de la validación y un
mensaje:

``` json
{
  "data": {
    "fullName": "Andrea Amaya",
    "identification": "1234567890",
    "email": "andrea@example.com",
    "cryptocurrency": "Bitcoin",
    "unitPrice": "156140722 COP",
    "quantity": "0.005",
    "total": "780703.61 COP"
  },
  "isValid": true,
  "message": "Los datos del comprobante son válidos."
}
```

Si falta alguno de los campos obligatorios, `isValid` será `false` y la
API devolverá el mensaje correspondiente.

## 6. Estructura del frontend

El proyecto `ReceiptGenerator` utiliza una estructura sencilla de HTML,
CSS y JavaScript:

``` text
ReceiptGenerator/
├── index.html
├── styles.css
└── app.js
```

-   `index.html`: define los elementos de la página, el campo para pegar
    el texto, la zona del comprobante y los botones.
-   `styles.css`: contiene los estilos de la interfaz y del comprobante.
-   `app.js`: realiza la petición a la API, construye la vista del
    comprobante y gestiona su descarga.

La captura del comprobante se realiza con `html2canvas`, cargado desde
un CDN en `index.html`.

## 7. Ejecución local

Para probar la herramienta en el entorno de desarrollo:

1.  Ejecutar el proyecto `MockReceiptGenerator` desde Visual Studio.
2.  Confirmar que la API esté disponible en `https://localhost:7189` o
    actualizar `API_URL` en `app.js` si el puerto cambia.
3.  Abrir `index.html` en un navegador.
4.  Pegar un resumen de compra que contenga los campos requeridos.
5.  Seleccionar **Generar comprobante**.
6.  Cuando se muestre la vista previa, seleccionar **Guardar
    comprobante**.
7.  Verificar que se descargue `comprobante-simulacion.png`.

El navegador necesita conexión a internet para cargar `html2canvas`
desde el CDN.

## 8. Comunicación entre frontend y API (CORS)

Como el frontend y la API se ejecutan desde orígenes diferentes, el
backend tiene configurada una política CORS para permitir las
solicitudes del frontend durante el desarrollo.

La configuración actual es permisiva (`AllowAnyOrigin`, `AllowAnyHeader`
y `AllowAnyMethod`) y está pensada para la prueba local. Antes de
desplegar la herramienta en un entorno compartido o productivo, debe
restringirse el origen permitido al dominio concreto del frontend.

## 9. Alcance y limitaciones

La herramienta tiene un alcance deliberadamente limitado:

-   Genera una representación visual de los datos de una compra
    simulada.
-   Descarga el comprobante como imagen PNG.
-   No realiza pagos ni transferencias.
-   No se conecta directamente con BitA.
-   No envía automáticamente el archivo a BitA; el usuario lo adjunta
    manualmente.
-   No verifica comprobantes bancarios ni confirma pagos.
-   La revisión y aprobación del pago corresponden al administrador
    dentro del flujo definido para BitA.

El comprobante debe mostrar claramente la leyenda:

**SIMULACIÓN --- SIN VALIDEZ BANCARIA**

## 10. Posibles mejoras

La presentación visual puede ajustarse posteriormente para alinearse con
la identidad gráfica de BitA. También se puede restringir la política
CORS y, si se requiere, sustituir la dependencia CDN por una copia local
de `html2canvas`.

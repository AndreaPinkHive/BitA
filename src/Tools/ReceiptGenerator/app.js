const API_URL = "https://localhost:7189/api/receipts/preview";

const receiptText = document.getElementById("receiptText");
const generateButton = document.getElementById("generateButton");
const receiptSection = document.getElementById("receiptSection");
const receipt = document.getElementById("receipt");

generateButton.addEventListener("click", async () => {
    const text = receiptText.value.trim();

    if (!text) {
        alert("Debes ingresar los datos de la compra.");
        return;
    }

    try {
        const response = await fetch(API_URL, {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({ text })
        });

        if (!response.ok) {
            throw new Error("No fue posible procesar los datos.");
        }

        const result = await response.json();

        if (!result.isValid) {
            alert(result.message);
            return;
        }

        showReceipt(result.data);
        receiptSection.hidden = false;

    } catch (error) {
        console.error(error);
        alert("No se pudo conectar con la API.");
    }
});

function showReceipt(data) {
    receipt.replaceChildren();

    const title = document.createElement("h2");
    title.textContent = "Comprobante de compra BitA";
    receipt.appendChild(title);

    const fields = [
        ["Nombre", data.fullName],
        ["Cédula", data.identification],
        ["Correo electrónico", data.email],
        ["Criptomoneda", data.cryptocurrency],
        ["Valor unitario", data.unitPrice],
        ["Cantidad", data.quantity],
        ["Total a pagar", data.total]
    ];

    fields.forEach(([label, value]) => {
        const paragraph = document.createElement("p");
        const strong = document.createElement("strong");

        strong.textContent = `${label}: `;
        paragraph.append(strong, document.createTextNode(value));

        receipt.appendChild(paragraph);
    });

    const warning = document.createElement("div");
    warning.className = "receipt-warning";
    warning.textContent = "SIMULACIÓN — SIN VALIDEZ BANCARIA";

    receipt.appendChild(warning);
}
const saveButton = document.getElementById("saveButton");

saveButton.addEventListener("click", async () => {
    try {
        const canvas = await html2canvas(receipt, {
            scale: 2,
            backgroundColor: "#ffffff"
        });

        const link = document.createElement("a");
        link.download = "comprobante-simulacion.png";
        link.href = canvas.toDataURL("image/png");
        link.click();

    } catch (error) {
        console.error(error);
        alert("No fue posible guardar el comprobante.");
    }
});
const items = document.querySelector("#order-items");
const template = items.rows[0].cloneNode(true);

// 使用相同的小數位數做整數運算，保留商品價格的十進位精度。
const scale = 28;
function scaledPrice(price) {
    const [whole, fraction = ""] = price.split(".");
    return BigInt(whole + fraction.padEnd(scale, "0"));
}

function formatAmount(amount) {
    const digits = amount.toString().padStart(scale + 1, "0");
    const fraction = digits.slice(-scale).replace(/0+$/, "");
    return digits.slice(0, -scale) + (fraction ? "." + fraction : "");
}

function updateItems() {
    let total = 0n;
    for (const [index, row] of Array.from(items.rows).entries()) {
        const product = row.querySelector("select");
        const quantity = row.querySelector("input");
        product.name = `Items[${index}].ProductId`;
        quantity.name = `Items[${index}].Quantity`;
        product.id = `Items_${index}__ProductId`;
        quantity.id = `Items_${index}__Quantity`;
        const option = product.selectedOptions[0];
        const price = option?.dataset.price;
        const units = /^\d{1,10}$/.test(quantity.value) ? BigInt(quantity.value) : 0n;
        const subtotal = scaledPrice(price || "0") * units;
        row.querySelector(".unit-price").textContent = price || "—";
        row.querySelector(".stock").textContent = option?.dataset.stock || "—";
        row.querySelector(".subtotal").textContent = formatAmount(subtotal);
        total += subtotal;
    }
    document.querySelector("#estimate").textContent = formatAmount(total);
}

document.querySelector("#add-item").addEventListener("click", () => {
    const row = template.cloneNode(true);
    row.querySelector("select").value = "";
    row.querySelector("input").value = "1";
    items.append(row);
    updateItems();
    row.querySelector("select").focus();
});

items.addEventListener("click", event => {
    if (event.target.closest(".remove-item")) {
        event.target.closest("tr").remove();
        updateItems();
    }
});
items.addEventListener("input", updateItems);
items.addEventListener("change", updateItems);
updateItems();

const $ = selector => document.querySelector(selector);
const products = $("#products");
const category = $("#category");
const search = $("#search");
const order = $("#order");
const login = $("#login");
const editor = $("#editor");
const details = $("#details");
const remove = $("#remove");
const editorForm = $("#editor form");
const money = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });
const pageSize = 8;
const samples = [
  "FON-001", "GAR-002", "MOC-003", "LUM-004", "TEN-005", "CAM-006",
  "CAN-007", "SOM-008", "REL-009", "OCU-010", "MOU-011", "CAD-012"
];

let catalog = [];
let page = 0;
let currentId;
let token = "";
let afterLogin;
let toastTimer;

function notify(message) {
  clearTimeout(toastTimer);
  $("#toast").textContent = message;
  toastTimer = setTimeout(() => $("#toast").textContent = "", 4000);
}

function setToken(value) {
  token = value;
  $("#access").classList.toggle("active", !!token);
  $("#access span").textContent = token ? "Sair do editor" : "Acesso de editor";
}

async function api(path, method = "GET", data, bearer) {
  const headers = {};
  if (data) headers["Content-Type"] = "application/json";
  if (bearer) headers.Authorization = "Bearer " + bearer;

  const response = await fetch("/api/" + path, {
    method, headers, body: JSON.stringify(data), redirect: "error"
  });
  if (!response.ok) {
    const messages = {
      400: "Confira o nome, a categoria, o SKU e o preço.",
      401: "Token inválido ou expirado. Gere um novo token.",
      403: "É necessário um token com o perfil editor.",
      404: "O produto não foi encontrado. Atualize o catálogo.",
      409: "Este SKU já está em uso. Escolha outro código."
    };
    const error = new Error(messages[response.status] || "A API não conseguiu concluir a operação.");
    error.status = response.status;
    throw error;
  }
  if (response.status !== 204) return response.json();
}

function message(error) {
  return error.status ? error.message : "Sem conexão com a API. Verifique se o servidor está ativo.";
}

function photo(element, sku) {
  const index = samples.indexOf(sku);
  element.classList.toggle("sample", index >= 0);
  if (index >= 0) {
    element.style.setProperty("--x", (index % 4) * 100 / 3 + "%");
    element.style.setProperty("--y", Math.floor(index / 4) * 50 + "%");
  }
}

function card(product) {
  const node = $("#card").content.firstElementChild.cloneNode(true);
  photo(node.querySelector(".photo"), product.sku);
  node.classList.toggle("high", product.priceInCents >= 10000000);
  node.querySelector("strong").textContent = product.name;
  node.querySelector(".group").textContent = product.category;
  node.querySelector(".sku").textContent = product.sku;
  node.querySelector(".price").textContent = money.format(product.priceInCents / 100);
  for (const [selector, label, action] of [
    [".inspect", "Ver", details], [".edit", "Editar", editor], [".delete", "Excluir", remove]
  ]) {
    const button = node.querySelector(selector);
    button.title = label + " " + product.name;
    if (action !== details) button.setAttribute("aria-label", button.title);
    button.onclick = () => openProduct(action, product.id);
  }
  return node;
}

function status(text, label, action) {
  $("#status").hidden = false;
  $("#status").textContent = text;
  const button = document.createElement("button");
  button.textContent = label;
  button.onclick = action;
  $("#status").append(button);
}

const normalize = value => value.normalize("NFD").replace(/\p{M}/gu, "").toLowerCase();
const compare = {
  id: (a, b) => a.id - b.id,
  recent: (a, b) => b.id - a.id,
  name: (a, b) => a.name.localeCompare(b.name, "pt-BR"),
  cheap: (a, b) => a.priceInCents - b.priceInCents,
  expensive: (a, b) => b.priceInCents - a.priceInCents
};

function render() {
  const term = normalize(search.value.trim());
  const matches = catalog.filter(p =>
    (!category.value || category.value === p.category) &&
    normalize(p.name + " " + p.sku).includes(term)
  ).sort(compare[order.value]);

  const total = matches.length;
  const pages = Math.ceil(total / pageSize);
  page = Math.max(0, Math.min(page, pages - 1));
  const start = page * pageSize;
  const end = Math.min(start + pageSize, total);
  products.replaceChildren(...matches.slice(start, end).map(card));
  $("#count").hidden = false;
  $("#count").textContent = total;
  $("#status").hidden = true;
  $(".pages").hidden = !total;
  $("#range").textContent = (start + 1) + "–" + end + " de " + total;
  $("#page").textContent = "Página " + (page + 1) + " de " + pages;
  $("#previous").disabled = page === 0;
  $("#next").disabled = page >= pages - 1;
  if (!catalog.length) {
    status("Nenhum produto cadastrado.", "Cadastrar primeiro produto", () => openProduct(editor));
  } else if (!total) {
    status("Nenhum produto encontrado.", "Limpar filtros", clearFilters);
  }
}

function clearFilters() {
  category.value = search.value = "";
  page = 0;
  render();
}

// The small demo keeps a local snapshot for accent-insensitive search and sorting.
async function refresh() {
  try {
    const items = [];
    let batch;
    do {
      batch = await api("products?limit=100&offset=" + items.length);
      items.push(...batch);
    } while (batch.length === 100);
    catalog = items;
    const selected = category.value;
    const names = [...new Set(items.map(p => p.category))].sort((a, b) => a.localeCompare(b, "pt-BR"));
    category.replaceChildren(new Option("Todas as categorias", ""), ...names.map(n => new Option(n, n)));
    $("#categories").replaceChildren(...names.map(n => new Option(n, n)));
    if (names.includes(selected)) category.value = selected;
    render();
  } catch (error) {
    status(message(error), "Tentar novamente", refresh);
  }
}

function authenticate(next) {
  afterLogin = next;
  $("#login [role=alert]").textContent = "";
  login.showModal();
}

async function openProduct(dialog, id) {
  if (dialog !== details && !token) return authenticate(() => openProduct(dialog, id));
  try {
    const product = id ? await api("products/" + id) : null;
    if (document.querySelector("dialog[open]")) return;
    currentId = id;
    if (dialog === details) {
      photo($("#details .photo"), product.sku);
      $("#detailTitle").textContent = product.name;
      $("#details .price").textContent = money.format(product.priceInCents / 100);
      const values = [product.category, product.sku, product.id];
      details.querySelectorAll("dd").forEach((dd, i) => dd.textContent = values[i]);
    } else if (dialog === editor) {
      $("#editTitle").textContent = id ? "Editar produto" : "Novo produto";
      editorForm.reset();
      if (product) {
        for (const key of ["name", "sku", "category"]) editorForm.elements[key].value = product[key];
        editorForm.elements.price.value = (product.priceInCents / 100).toFixed(2).replace(".", ",");
      }
    } else {
      $("#remove strong").textContent = product.name;
    }
    const alert = dialog.querySelector("[role=alert]");
    if (alert) alert.textContent = "";
    dialog.showModal();
  } catch (error) {
    notify(message(error));
    if (error.status === 404) await refresh();
  }
}

async function save(form) {
  const deleting = form === $("#remove form");
  const creating = !currentId;
  let data;
  if (!deleting) {
    const fields = new FormData(form);
    const cents = Math.round(Number(fields.get("price").replace(",", ".")) * 100);
    if (!Number.isInteger(cents) || cents < 1 || cents > 2147483647) {
      form.querySelector("[role=alert]").textContent = "Informe um preço de R$ 0,01 a R$ 21.474.836,47.";
      return;
    }
    data = {
      name: fields.get("name").trim(), category: fields.get("category").trim(),
      sku: fields.get("sku"), priceInCents: cents
    };
  }
  const path = creating ? "products" : "products/" + currentId;
  await api(path, deleting ? "DELETE" : creating ? "POST" : "PUT", data, token);
  form.closest("dialog").close();
  notify(deleting ? "Produto excluído." : creating ? "Produto cadastrado." : "Produto atualizado.");
  if (creating) {
    order.value = "recent";
    category.value = search.value = "";
    page = 0;
  }
  await refresh();
}

for (const form of document.forms) {
  const dialog = form.closest("dialog");
  form.onsubmit = async event => {
    event.preventDefault();
    if (dialog !== login && !token) return authenticate(() => form.requestSubmit());
    const controls = form.querySelectorAll("button");
    controls.forEach(button => button.disabled = true);
    dialog.oncancel = event => event.preventDefault();
    const alert = form.querySelector("[role=alert]");
    alert.textContent = "";
    try {
      if (dialog === login) {
        const value = form.elements.token.value.trim().replace(/^Bearer\s+/i, "");
        await api("editor", "GET", undefined, value);
        setToken(value);
        login.close();
        afterLogin?.();
      } else {
        await save(form);
      }
    } catch (error) {
      if (dialog !== login && [401, 403].includes(error.status)) {
        setToken("");
        authenticate(() => form.requestSubmit());
      } else {
        alert.textContent = message(error);
      }
    } finally {
      controls.forEach(button => button.disabled = false);
      dialog.oncancel = null;
    }
  };
}

login.onclose = () => $("#login form").reset();
$("#access").onclick = () => token ? setToken("") : authenticate();
$("#create").onclick = () => openProduct(editor);
$("#change").onclick = () => { details.close(); openProduct(editor, currentId); };
document.querySelectorAll("[data-close]").forEach(button => {
  button.onclick = () => button.closest("dialog").close();
});
for (const field of [search, category, order]) {
  field.oninput = () => { page = 0; render(); };
}
const views = document.querySelectorAll(".views button");
views.forEach((button, index) => {
  button.onclick = () => {
    products.classList.toggle("list", index === 1);
    views.forEach(view => view.setAttribute("aria-pressed", view === button));
  };
});
function turn(direction) {
  page += direction;
  render();
  $(".heading").scrollIntoView();
}
$("#previous").onclick = () => turn(-1);
$("#next").onclick = () => turn(1);
fetch("/swagger/v1/swagger.json").then(response => $(".docs").hidden = !response.ok).catch(() => {});
refresh();

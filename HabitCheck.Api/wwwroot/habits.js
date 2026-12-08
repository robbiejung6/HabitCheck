const form = document.querySelector("#access");
const input = document.querySelector("#token");
const statusLine = document.querySelector("#status");
const results = document.querySelector("#habits");

async function request(path, token, body, operation = "load habits or history", allowedStatus) {
  const response = await fetch(path, {
    method: body ? "POST" : "GET",
    headers: body
      ? { Authorization: `Bearer ${token}`, "Content-Type": "application/json" }
      : { Authorization: `Bearer ${token}` },
    body: body ? JSON.stringify(body) : undefined,
    cache: "no-store",
    redirect: "error"
  });
  if (response.status === 401 || response.status === 403) {
    throw new Error("Access denied. Generate a fresh demo token and try again.");
  }
  if (!response.ok && response.status !== allowedStatus) {
    throw new Error(`Could not ${operation} (HTTP ${response.status}).`);
  }
  return response;
}

function errorText(error) {
  return error instanceof TypeError
    ? "Could not reach the API. Check that it is running and try again."
    : error.message;
}

function habitCard(habit, history, token) {
  const card = document.createElement("article");
  const heading = document.createElement("h2");
  heading.textContent = habit.name;
  const caption = document.createElement("p");
  const list = document.createElement("ul");
  const dates = new Set(history.map(entry => entry.date));
  function renderDates() {
    caption.textContent = dates.size ? "Recorded check-ins:" : "No check-ins recorded yet.";
    list.replaceChildren(...Array.from(dates).sort().map(date => {
      const item = document.createElement("li");
      item.textContent = date;
      return item;
    }));
  }
  renderDates();
  const button = document.createElement("button");
  button.textContent = "Check in today";
  button.setAttribute("aria-label", `Check in today for ${habit.name}`);
  const feedback = document.createElement("p");
  feedback.setAttribute("role", "status");
  button.addEventListener("click", async () => {
    const now = new Date();
    const date = [now.getFullYear(), String(now.getMonth() + 1).padStart(2, "0"),
      String(now.getDate()).padStart(2, "0")].join("-");
    if (dates.has(date)) {
      feedback.textContent = `Already checked in for ${date}.`;
      return;
    }
    button.disabled = true;
    feedback.textContent = "Saving check-in...";
    try {
      const response = await request(`/api/habits/${habit.id}/check-ins`, token, { date }, "save check-in", 409);
      dates.add(date);
      renderDates();
      feedback.textContent = response.status === 409
        ? `Already checked in for ${date}.` : `Checked in for ${date}.`;
    } catch (error) {
      feedback.textContent = errorText(error);
    } finally {
      button.disabled = false;
    }
  });
  card.append(heading, caption, list, button, feedback);
  return card;
}

function addHabitForm(token) {
  const createForm = document.querySelector("#new-habit").content.firstElementChild.cloneNode(true);
  const nameInput = createForm.querySelector("input");
  const button = createForm.querySelector("button");
  createForm.addEventListener("submit", async event => {
    event.preventDefault();
    nameInput.disabled = button.disabled = true;
    statusLine.textContent = "Adding habit...";
    try {
      const response = await request("/api/habits", token, { name: nameInput.value.trim() }, "add habit");
      const habit = await response.json();
      if (!createForm.isConnected) return;
      results.append(habitCard(habit, [], token));
      createForm.reset();
      statusLine.textContent = `Added ${habit.name}.`;
    } catch (error) {
      if (createForm.isConnected) statusLine.textContent = errorText(error);
    } finally {
      nameInput.disabled = button.disabled = false;
    }
  });
  return createForm;
}

form.addEventListener("submit", async event => {
  event.preventDefault();
  const token = input.value.trim();
  form.reset();
  results.replaceChildren();
  const button = form.querySelector("button");
  button.disabled = true;
  input.disabled = true;
  statusLine.textContent = "Loading habits and check-ins...";
  try {
    const habits = await (await request("/api/habits", token)).json();
    const content = document.createDocumentFragment();
    content.append(addHabitForm(token));
    for (const habit of habits) {
      const history = await (await request(`/api/habits/${habit.id}/check-ins`, token)).json();
      content.append(habitCard(habit, history, token));
    }
    results.append(content);
    statusLine.textContent = habits.length ? "Your check-in history is up to date." : "You have no habits yet.";
  } catch (error) {
    statusLine.textContent = errorText(error);
  } finally {
    input.disabled = false;
    button.disabled = false;
  }
});

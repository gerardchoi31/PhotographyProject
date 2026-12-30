// Shows the hours that are free, and the photographer's event types, as soon as a choice changes. The Show times button does the same without it.
// Opens the visitor's details in a popup from the Book button. Without it, the details are part of the page.

// The choices that decide which hours are free. The event type does not.
const choiceNames = ["PhotographerId", "date", "from", "to"];
const regionIds = ["date-notices", "booking-dates", "time-notices", "booking-hours", "booking-event-types"];

const form = document.getElementById("booking-form");
const showTimes = document.getElementById("show-times");
let latestRequest;

// The same messages as the server's. The photographer's is not on a page locked to one.
const missingMessages = {
    PhotographerId: ["photographer-error", "Choose a photographer from the list."],
    EventTypeId: ["event-type-error", "Choose an event type."],
    date: ["date-error", "Choose a date."],
    from: ["from-error", "Choose a from time."],
    to: ["to-error", "Choose a to time."]
};
const popup = document.getElementById("details");
const book = document.getElementById("book");
const save = document.getElementById("save");
const cancel = document.getElementById("cancel");
let isMissingShown = false;
let savingTimer;

form.addEventListener("change", event => {
    const { name } = event.target;

    if (name in missingMessages && isMissingShown) {
        showMissing();
    } else if (name === "EventTypeId") {
        // Clears the server's message about the earlier choice. A refresh does that for the date and times.
        showError(name, false);
    }

    if (choiceNames.includes(name)) {
        refresh();
    }
});

book.addEventListener("click", event => {
    event.preventDefault();
    startBooking();
});

document.getElementById("enter").addEventListener("click", event => {
    event.preventDefault();

    if (popup.open) {
        save.click();
    } else {
        startBooking();
    }
});

save.addEventListener("click", event => {
    // A refresh can clear a choice while the popup is open. The browser can't point to it behind the popup.
    if (findMissing().length > 0) {
        event.preventDefault();
        popup.close();
        startBooking();
    }
});

cancel.addEventListener("click", closePopup);

popup.addEventListener("cancel", event => {
    event.preventDefault();
    closePopup();
});

popup.addEventListener("keydown", event => {
    // Browsers let a second Escape close a popup that refused the first one.
    if (event.key === "Escape" && isSaving()) {
        event.preventDefault();
    }
});

form.addEventListener("submit", event => {
    if (event.submitter !== save) {
        return;
    }

    if (isSaving()) {
        event.preventDefault();
    } else {
        // Released after a while, because a page whose request was stopped gets no event.
        // Longer than the 10 seconds that saving can wait for the mail server.
        setSaving(true);
        savingTimer = setTimeout(() => setSaving(false), 15000);
    }
});

// The Back button can bring this page back as it was left, with times that may have been taken since.
window.addEventListener("pageshow", event => {
    setSaving(false);

    if (event.persisted) {
        popup.close();
        refresh();
    }
});

if (popup.open) {
    // Opened by the server for its messages. Only a script can open it over the page.
    popup.close();
    openPopup(popup.querySelector("[aria-invalid]"));
}

function startBooking() {
    const [firstMissing] = showMissing();

    if (firstMissing) {
        const error = document.getElementById(missingMessages[firstMissing][0]);
        const field = form.querySelector(`[name="${firstMissing}"]`) ?? error.closest("[tabindex]");
        field.focus({ preventScroll: true });
        error.scrollIntoView({ block: "center" });
        return;
    }

    // Errors from an earlier attempt, about choices that have been made again since.
    document.getElementById("choice-errors")?.remove();
    openPopup(document.getElementById("first-name"));
}

function openPopup(field) {
    describeChoices();
    popup.showModal();
    field.focus();
}

function closePopup() {
    // A booking being saved can't be called back.
    if (!isSaving()) {
        popup.close();
        book.focus();
    }
}

function isSaving() {
    return save.hasAttribute("aria-disabled");
}

function setSaving(isStarting) {
    clearTimeout(savingTimer);

    for (const button of [save, cancel]) {
        if (isStarting) {
            button.setAttribute("aria-disabled", "true");
        } else {
            button.removeAttribute("aria-disabled");
        }
    }
}

function findMissing() {
    const entered = new FormData(form);
    return Object.keys(missingMessages).filter(name => isAskedFor(name) && !entered.get(name));
}

function isAskedFor(name) {
    // The place for the event type's message is there even when the photographer has none to choose from.
    return document.getElementById(name === "EventTypeId" ? "event-type" : missingMessages[name][0]) !== null;
}

// Shows a message beside each choice still to make, clears the others, and returns the names of those missing.
function showMissing() {
    const missing = findMissing();
    isMissingShown = missing.length > 0;

    for (const name of Object.keys(missingMessages)) {
        showError(name, missing.includes(name));
    }

    return missing;
}

function showError(name, isMissing) {
    const [errorId, message] = missingMessages[name];
    const error = document.getElementById(errorId);

    if (error) {
        error.textContent = isMissing ? message : "";
        error.className = isMissing ? "field-validation-error" : "field-validation-valid";
    }

    // Only the photographer and event type are selectors.
    const selector = form.querySelector(`select[name="${name}"]`);

    if (isMissing) {
        selector?.setAttribute("aria-invalid", "true");
    } else {
        selector?.removeAttribute("aria-invalid");
    }
}

function describeChoices() {
    const isComplete = findMissing().length === 0;
    document.getElementById("chosen").hidden = !isComplete;

    if (isComplete) {
        const [date, from, to] = ["date", "from", "to"].map(name => form.querySelector(`[name="${name}"]:checked`));
        document.getElementById("chosen-time").textContent =
            `${date.getAttribute("aria-label")}, ${from.labels[0].textContent} to ${to.labels[0].textContent}`;

        const photographer = document.getElementById("photographer");

        if (photographer) {
            document.getElementById("chosen-photographer").textContent = photographer.selectedOptions[0].text;
        }

        const eventType = document.getElementById("event-type");
        document.getElementById("chosen-event-type").textContent = eventType?.value ? eventType.selectedOptions[0].text : "";
    }
}

async function refresh() {
    latestRequest?.abort();
    latestRequest = new AbortController();
    const { signal } = latestRequest;

    try {
        const response = await fetch(showTimes.formAction, { method: "POST", body: readChoices(), signal });

        if (response.ok) {
            const page = new DOMParser().parseFromString(await response.text(), "text/html");
            const eventTypeId = document.getElementById("event-type")?.value;
            regionIds.forEach(id => updateRegion(document.getElementById(id), page.getElementById(id)));
            keepEventType(eventTypeId);
            describeChoices();

            if (isMissingShown) {
                showMissing();
            }
        }
    } catch {
        // A newer choice replaced this request, or it failed. The button still works, and booking checks again.
    }
}

// Posted, not put in the address, and without the visitor's details, which the hours do not depend on.
function readChoices() {
    const entered = new FormData(form);
    const choices = new FormData();

    for (const name of [...choiceNames, "__RequestVerificationToken"]) {
        if (entered.has(name)) {
            choices.set(name, entered.get(name));
        }
    }

    // The months on the page, which differ from the selectors until Show months is pressed.
    for (const name of ["month", "year"]) {
        choices.set(name, form.elements[name].querySelector("option[selected]").value);
    }

    return choices;
}

// Chooses it again here, because it can change while a refresh is on its way. Another photographer's list doesn't have it.
function keepEventType(eventTypeId) {
    const options = document.getElementById("event-type")?.options ?? [];
    const kept = [...options].find(option => option.value === eventTypeId);

    if (kept) {
        kept.selected = true;
    }
}

function updateRegion(region, updated) {
    // Screen readers would announce an unchanged notice again.
    if (!updated || region.innerHTML === updated.innerHTML) {
        return;
    }

    const focusedId = region.contains(document.activeElement) ? document.activeElement.id : null;
    region.replaceChildren(...updated.childNodes);

    if (focusedId) {
        // The focused choice may have been crossed out.
        (document.getElementById(focusedId) ?? region).focus({ preventScroll: true });
    }
}

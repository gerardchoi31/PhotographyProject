// Shows the hours that are free as soon as a choice changes. The Show times button does the same without it.
const choiceNames = ["PhotographerId", "date", "from", "to"];
const regionIds = ["date-notices", "booking-dates", "time-notices", "booking-hours"];

const form = document.getElementById("booking-form");
const showTimes = document.getElementById("show-times");
let latestRequest;

form.addEventListener("change", event => {
    if (choiceNames.includes(event.target.name)) {
        refresh();
    }
});

async function refresh() {
    latestRequest?.abort();
    latestRequest = new AbortController();
    const { signal } = latestRequest;

    try {
        const response = await fetch(showTimes.formAction, { method: "POST", body: readChoices(), signal });

        if (response.ok) {
            const page = new DOMParser().parseFromString(await response.text(), "text/html");
            regionIds.forEach(id => updateRegion(document.getElementById(id), page.getElementById(id)));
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

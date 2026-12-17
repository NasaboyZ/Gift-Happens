import assert from "node:assert/strict";
import test from "node:test";

import { formatChf, parseBudgetRappen } from "../features/gift-finder/budget.ts";
import { recommendationErrorMessage, requestRecommendations } from "../lib/api.ts";

test("parses CHF amounts as exact integer rappen within the API limits", () => {
  for (const [input, rappen] of [
    ["80.00", 8000], [" 0.01 ", 1], ["1000", 100000], ["1000,00", 100000], ["9.9", 990],
  ]) {
    assert.equal(parseBudgetRappen(input), rappen);
  }
  for (const input of ["", "0", "-1", "1000.01", "9.001", "8e1", "80 CHF", "9.", "9,9.0"]) {
    assert.equal(parseBudgetRappen(input), undefined, input);
  }
  assert.match(formatChf(3990), /^CHF\s39\.90$/);
});

test("posts the contract fields to the same-origin endpoint, including an explicit null budget", async (t) => {
  const result = { status: "clarify", intent: { maxBudgetRappen: null }, items: [], question: "Was macht die Person gern?" };
  const transport = t.mock.method(globalThis, "fetch", async () => Response.json(result));
  const input = { query: "Ein Geschenk für jemanden.", maxBudgetRappen: null };
  const signal = new AbortController().signal;

  assert.deepEqual(await requestRecommendations(input, signal), result);
  assert.equal(transport.mock.callCount(), 1);
  const [url, options] = transport.mock.calls[0].arguments;
  assert.equal(url, "/api/v1/recommendations");
  assert.equal(options.method, "POST");
  assert.equal(options.signal, signal);
  assert.deepEqual(JSON.parse(options.body), input);
});

test("maps known failures to Swiss German UI text without exposing server messages", async (t) => {
  const input = { query: "Mein Vater mag Kaffee.", maxBudgetRappen: 8000 };
  const signal = new AbortController().signal;
  const cases = [
    [400, "invalid_request", /Beschreibung und dein Budget/],
    [429, null, /Zu viele Anfragen/],
    [503, "catalog_unavailable", /Katalog ist gerade nicht erreichbar/],
    [500, "request_failed", /Suche ist gerade fehlgeschlagen/],
  ];
  const transport = t.mock.method(globalThis, "fetch", async () => { throw new TypeError("Fetch failed"); });
  await assert.rejects(requestRecommendations(input, signal), (error) =>
    /Suche ist gerade fehlgeschlagen/.test(recommendationErrorMessage(error)));

  for (const [status, code, pattern] of cases) {
    transport.mock.mockImplementationOnce(async () => Response.json({ code, title: "Raw server details" }, {
      status,
      headers: { "content-type": "application/problem+json" },
    }));
    await assert.rejects(requestRecommendations(input, signal), (error) => {
      const message = recommendationErrorMessage(error);
      assert.doesNotMatch(message, /Raw server details/);
      return pattern.test(message);
    });
  }
});

test("rejects unexpected result statuses and oversized item lists", async (t) => {
  const input = { query: "Mein Vater mag Kaffee.", maxBudgetRappen: 8000 };
  const signal = new AbortController().signal;
  const transport = t.mock.method(globalThis, "fetch");
  for (const result of [
    { status: "unknown", intent: {}, items: [] },
    { status: "results", intent: {}, items: Array(7).fill({}) },
  ]) {
    transport.mock.mockImplementationOnce(async () => Response.json(result));
    await assert.rejects(requestRecommendations(input, signal), /Unexpected recommendation response/);
  }
});

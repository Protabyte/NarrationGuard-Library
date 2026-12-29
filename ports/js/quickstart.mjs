import assert from "node:assert/strict";
import { check } from "./narrationguard.mjs";

const original = "Priya lent Marco 20 dollars.";
const result = check({ original, rewording: "Marco lent Priya 20 dollars." });
assert.equal(result.verdict, "refused");
assert.equal(result.text, original);
assert.deepEqual(result.reasons, ["binding-changed"]);
console.log(result.verdict, "(" + result.reasons[0] + ")");
console.log(result.text);

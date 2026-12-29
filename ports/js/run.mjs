import { createInterface } from "node:readline";
import { check } from "./narrationguard.mjs";
for await (const line of createInterface({ input: process.stdin })) {
  const { evaluator, ...request } = JSON.parse(line);
  let calls = 0;
  function judge() {
    calls++;
    if (evaluator.behaviour === "throws") throw Error();
    return evaluator.behaviour.slice(5);
  }
  const answer = check(request, evaluator ? judge : undefined);
  if (evaluator) answer.evaluatorCalls = calls;
  console.log(JSON.stringify(answer));
}

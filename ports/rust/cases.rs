use narrationguard::{Evaluator, Judgment, Pair, check, check_set};
use serde_json::{Value, json};
use std::io::{self, BufRead};

fn run(input: Value) -> Value {
    let pairs: Vec<Pair> = input.get("replacements")
        .map(|v| serde_json::from_value(v.clone()).unwrap()).unwrap_or_default();
    let mut calls = 0;
    let mut judge = |_: &str, _: &str| {
        calls += 1;
        match input["evaluator"]["behaviour"].as_str().unwrap() {
            "says-faithful" => Judgment::Faithful,
            "says-unfaithful" => Judgment::Unfaithful,
            "throws" => panic!("synthetic evaluator error"),
            _ => Judgment::Unavailable,
        }
    };
    let evaluator = input.get("evaluator").map(|_| &mut judge as &mut Evaluator);
    let many = input.get("originals").is_some();
    let result = if many {
        let originals: Vec<String> = serde_json::from_value(input["originals"].clone()).unwrap();
        let edits: Vec<_> = input["rewordings"].as_array().unwrap().iter()
            .map(|v| (v["index"].as_u64().unwrap_or(u64::MAX) as usize,
                      v["text"].as_str().unwrap().to_owned()))
            .collect();
        check_set(&originals, &edits, &pairs, evaluator)
    } else {
        check(input["original"].as_str().unwrap(), input["rewording"].as_str().unwrap(), &pairs, evaluator)
    };
    let mut answer = json!({
        "verdict": result.verdict, "reasons": result.reasons,
        "semanticStatus": result.semantic_status, "ruleset": result.ruleset
    });
    if many {
        answer["texts"] = json!(result.texts);
        answer["refusedIndexes"] = json!(result.refused_indexes);
    } else {
        answer["text"] = json!(result.texts[0]);
    }
    if input.get("evaluator").is_some() {
        answer["evaluatorCalls"] = json!(calls);
    }
    answer
}

fn main() {
    for line in io::stdin().lock().lines() {
        let input = serde_json::from_str(&line.unwrap()).unwrap();
        println!("{}", run(input));
    }
}

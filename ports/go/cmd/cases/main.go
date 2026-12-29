package main

import (
	"encoding/json"
	ng "github.com/Protabyte/NarrationGuard-Library/ports/go"
	"io"
	"os"
)

func main() {
	in, out := json.NewDecoder(os.Stdin), json.NewEncoder(os.Stdout)
	for {
		var x struct {
			Original, Rewording string
			Originals           []string
			Rewordings          []ng.Indexed
			Replacements        []ng.Pair
			Evaluator           *struct{ Behaviour string }
		}
		if err := in.Decode(&x); err == io.EOF {
			return
		} else if err != nil {
			panic(err)
		}
		calls := 0
		var e ng.Evaluator
		if x.Evaluator != nil {
			e = func(a, b string) string {
				calls++
				if x.Evaluator.Behaviour == "throws" {
					panic("synthetic")
				}
				return x.Evaluator.Behaviour[5:]
			}
		}
		var r ng.Result
		if x.Originals == nil {
			r = ng.Check(x.Original, x.Rewording, x.Replacements, e)
		} else {
			r = ng.CheckSet(x.Originals, x.Rewordings, x.Replacements, e)
		}
		answer := map[string]any{"verdict": r.Verdict, "ruleset": r.Ruleset, "reasons": r.Reasons, "semanticStatus": r.SemanticStatus}
		if x.Originals == nil {
			answer["text"] = r.Texts[0]
		} else {
			answer["texts"] = r.Texts
			answer["refusedIndexes"] = r.RefusedIndexes
		}
		if e != nil {
			answer["evaluatorCalls"] = calls
		}
		if err := out.Encode(answer); err != nil {
			panic(err)
		}
	}
}

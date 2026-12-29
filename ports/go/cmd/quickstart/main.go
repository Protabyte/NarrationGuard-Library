package main

import (
	"fmt"

	ng "github.com/Protabyte/NarrationGuard-Library/ports/go"
)

func main() {
	const original = "Priya lent Marco 20 dollars."
	r := ng.Check(original, "Marco lent Priya 20 dollars.", nil, nil)
	if r.Verdict != "refused" || r.Texts[0] != original || len(r.Reasons) != 1 || r.Reasons[0] != "binding-changed" {
		panic("unexpected result")
	}
	fmt.Printf("%s (%s)\n%s\n", r.Verdict, r.Reasons[0], r.Texts[0])
}

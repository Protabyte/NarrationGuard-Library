package narrationguard

import "testing"

func TestLayoutAcrossSet(t *testing.T) {
	for _, tc := range []struct {
		marker  string
		verdict string
	}{
		{"Q\u0085Z", "refused"},
		{"Q\uFFFDZ", "accepted-by-checks"},
	} {
		originals := []string{"The balance was −.87 degrees.", tc.marker}
		edits := []Indexed{{0, "The balance was -.87 degrees."}, {1, tc.marker}}
		got := CheckSet(originals, edits, nil, nil)
		if got.Verdict != tc.verdict {
			t.Errorf("%+q got %s, want %s", tc.marker, got.Verdict, tc.verdict)
		}
	}
}

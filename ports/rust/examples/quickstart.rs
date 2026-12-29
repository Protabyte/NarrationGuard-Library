use narrationguard::check;

fn main() {
    let original = "Priya lent Marco 20 dollars.";
    let result = check(original, "Marco lent Priya 20 dollars.", &[], None);
    assert_eq!(result.verdict, "refused");
    assert_eq!(result.texts, [original]);
    assert_eq!(result.reasons, ["binding-changed"]);
    println!("{} ({})\n{}", result.verdict, result.reasons[0], result.texts[0]);
}

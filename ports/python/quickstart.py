from narrationguard import check

original = "Priya lent Marco 20 dollars."
answer = check({"original": original, "rewording": "Marco lent Priya 20 dollars."})
if (answer["verdict"], answer["text"], answer["reasons"]) != ("refused", original, ["binding-changed"]):
    raise RuntimeError("unexpected result")
print(answer["verdict"], "(" + answer["reasons"][0] + ")")
print(answer["text"])

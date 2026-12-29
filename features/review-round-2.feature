# Proposed scenarios, contract 0.2-draft. Synthetic data. Not reviewed.
Feature: Findings of the second independent review
  The review of commit 6a6a1d8 found changed meanings that the rules accepted. Each scenario holds one finding or a limit of its correction.

  @NG-R036 @NG-R035 @NG-R004 @case:NG-118
  Scenario: A caller's pair would change a link without a scheme
    Given the original "Log in at guest.example.org."
    And the caller allows "visitor" in place of "guest"
    When the rewording "Log in at visitor.example.org." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "link-or-markup", "content-changed"
    And the text to show is the original

  @NG-R036 @NG-R035 @case:NG-119
  Scenario: A caller's pair would change a placeholder
    Given the original "Dear {guest}, the hall is booked."
    And the caller allows "visitor" in place of "guest"
    When the rewording "Dear {visitor}, the hall is booked." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R035 @NG-R016 @case:NG-120
  Scenario: A caller's pair would change a word to be typed
    Given the original "Type guest to confirm."
    And the caller allows "visitor" in place of "guest"
    When the rewording "Type visitor to confirm." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R011 @case:NG-121
  Scenario: A contraction denies a value
    Given the original "The default is not published."
    When the rewording "The default isn't published." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R011 @case:NG-122
  Scenario: A contraction takes the negation from a noun
    Given the original "We have not signed contracts but verbal promises."
    When the rewording "We haven't signed contracts but verbal promises." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R007 @case:NG-123
  Scenario: A year and the word percent become a figure
    Given the original "In 2026 percent changes were small."
    When the rewording "In 2026% changes were small." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R023 @NG-R008 @case:NG-124
  Scenario: A remainder becomes a share
    Given the original "The remainder is 17 % n."
    When the rewording "The remainder is 17 percent n." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R036 @NG-R023 @case:NG-125
  Scenario: White space in quoted text is lost
    Given the original 'The passphrase is "blue  sky".'
    When the rewording 'The passphrase is "blue sky".' is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R013 @case:NG-126
  Scenario: Two forms of a percentage change places
    Given the original "The correct form is 12%. The wrong one is 12 percent."
    When the rewording "The correct form is 12 percent. The wrong one is 12%." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed"
    And the text to show is the original

  @NG-R035 @NG-R014 @case:NG-128
  Scenario: Two parties become one through a hyphen
    Given the original "The customer pays the account-holder."
    And the caller allows "account holder" in place of "customer"
    When the rewording "The account holder pays the account-holder." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R025 @case:NG-129
  Scenario: A grouped percentage in words
    Given the original "Traffic rose 1,200%."
    When the rewording "Traffic rose 1,200 percent." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R023 @NG-R007 @case:NG-130
  Scenario: A comma that can be a decimal sign
    Given the original "Diesel cost €1,459 per litre."
    When the rewording "Diesel cost €1459 per litre." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R023 @NG-R008 @case:NG-131
  Scenario: A year of death becomes a negative number
    Given the original "Priya Shah (-2019) was the first chair."
    When the rewording "Priya Shah (−2019) was the first chair." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R023 @case:NG-132
  Scenario: A minus before a number of degrees
    Given the original "At -5 degrees the pipes freeze."
    When the rewording "At −5 degrees the pipes freeze." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R023 @case:NG-133
  Scenario: A contraction of has not
    Given the original "The fee has not been paid."
    When the rewording "The fee hasn't been paid." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R035 @NG-R036 @case:NG-134
  Scenario: A caller's pair beside a decade
    Given the original "The guest saw the 1990’s list."
    And the caller allows "visitor" in place of "guest"
    When the rewording "The visitor saw the 1990’s list." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R035 @NG-R014 @case:NG-135
  Scenario: The other phrase stands in an email address
    Given the original "The guest writes to visitor@example.org."
    And the caller allows "visitor" in place of "guest"
    When the rewording "The visitor writes to visitor@example.org." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R036 @NG-R023 @case:NG-136
  Scenario: The text for a form changes
    Given the original "Enter “12%” in the box."
    When the rewording "Enter “12 percent” in the box." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R023 @NG-R013 @case:NG-137
  Scenario: An instruction about commas is turned round
    Given the original "Write $1,200, not $1200, on the form."
    When the rewording "Write $1200, not $1,200, on the form." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed"
    And the text to show is the original

  @NG-R023 @NG-R009 @case:NG-138
  Scenario: What follows needs the replaced word
    Given the original "The number fell 5 percent; three trees did too."
    When the rewording "The number decreased 5 percent; three trees did too." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "direction-changed"
    And the text to show is the original

  @NG-R035 @NG-R014 @case:NG-139
  Scenario: The other party stands in the singular
    Given the original "The guests pay for each visitor."
    And the caller allows "visitors" in place of "guests"
    When the rewording "The visitors pay for each visitor." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R011 @case:NG-140
  Scenario: A negation that covers two words
    Given the original "The club could or would not pay."
    When the rewording "The club could or wouldn't pay." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "certainty-changed"
    And the text to show is the original

  @NG-R036 @NG-R035 @case:NG-141
  Scenario: A caller's pair would change a file name with a space
    Given the original "Open the guest list.csv."
    And the caller allows "visitor" in place of "guest"
    When the rewording "Open the visitor list.csv." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R007 @case:NG-142
  Scenario: The last ward becomes a percentage
    Given the original "Turnout in wards 1 to 5 percent"
    When the rewording "Turnout in wards 1 to 5%" is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R023 @NG-R008 @case:NG-143
  Scenario: A dash becomes a minus
    Given the original "Tell members what the new rate is -5 percent."
    When the rewording "Tell members what the new rate is −5 percent." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R023 @case:NG-144
  Scenario: A percentage after to
    Given the original "Turnout rose to 12%."
    When the rewording "Turnout rose to 12 percent." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R036 @NG-R031 @case:NG-127
  Scenario: A value moves to another column in a table sent as a set
    Given these original sentences
      | index | text |
      | 0 | Room   Open   Closed |
      | 1 | Hall          9 |
    When these rewordings are checked as one set
      | index | text |
      | 0 | Room   Open   Closed |
      | 1 | Hall   9 |
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the refused indexes are 1
    And the texts to show are the originals

  @NG-R023 @NG-R010 @case:NG-145
  Scenario: A conclusion becomes an order
    Given the original "The manager must not know about the new fee."
    When the rewording "The manager mustn't know about the new fee." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "certainty-changed"
    And the text to show is the original

  @NG-R035 @NG-R014 @case:NG-146
  Scenario: The other party is written as two words
    Given the original "The resident pays the home owner."
    And the caller allows "homeowner" in place of "resident"
    When the rewording "The homeowner pays the home owner." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R035 @NG-R023 @case:NG-147
  Scenario: A caller's pair brings in a thing for T4
    Given the original "The entry is not paid."
    And the caller allows "booking" in place of "entry"
    When the rewording "The booking isn't paid." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "content-changed"
    And the text to show is the original

  @NG-R023 @case:NG-148
  Scenario: A grouped amount beside one with cents
    Given the original "The ticket cost $12.50 and the hall cost $1,200."
    When the rewording "The ticket cost $12.50 and the hall cost $1200." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R023 @NG-R038 @case:NG-149
  Scenario: Two ways to write the percent sign change places
    Given the original "The old style was 12 %. The new style is 12%."
    When the rewording "The old style was 12%. The new style is 12 %." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R036 @NG-R023 @case:NG-151
  Scenario: Text quoted by character references
    Given the original "The label reads &quot;Turnout rose 12% in May&quot;."
    When the rewording "The label reads &quot;Turnout rose 12 percent in May&quot;." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R023 @NG-R011 @case:NG-152
  Scenario: A negation that covers two words with a title between them
    Given the original "The club could or Dr. Shah would not attend."
    When the rewording "The club could or Dr. Shah wouldn't attend." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "certainty-changed"
    And the text to show is the original

  @NG-R023 @NG-R011 @case:NG-153
  Scenario: Not belongs to a noun after do
    Given the original "We do not change requests but repairs."
    When the rewording "We don't change requests but repairs." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "content-changed"
    And the text to show is the original

  @NG-R035 @NG-R042 @case:NG-154
  Scenario: A caller's pair with the word other
    Given the original "No outsider may use the pool."
    And the caller allows "other person" in place of "outsider"
    When the rewording "No other person may use the pool." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "configuration-invalid"
    And the text to show is the original

  @NG-R035 @NG-R014 @case:NG-155
  Scenario: Two parties get one word through two pairs
    Given the original "The tenant pays the lodgers 5 dollars."
    And the caller allows "member" in place of "tenant"
    And the caller allows "members" in place of "lodgers"
    When the rewording "The member pays the members 5 dollars." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @case:NG-156
  Scenario: A sentence after one in brackets
    Given the original "(The hall is shut.) The gate is not locked."
    When the rewording "(The hall is shut.) The gate isn't locked." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R023 @NG-R022 @case:NG-157
  Scenario: A name with an unsupported letter before a contraction
    Given the original "Ms Nguyễn does not own the hall."
    When the rewording "Ms Nguyễn doesn't own the hall." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R035 @case:NG-159
  Scenario: Two pairs for the two forms of one word
    Given the original "The women pay the fee."
    And the caller allows "client" in place of "woman"
    And the caller allows "clients" in place of "women"
    When the rewording "The clients pay the fee." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R023 @case:NG-160
  Scenario: An ampersand inside a name
    Given the original "The R&D budget rose 12%."
    When the rewording "The R&D budget rose 12 percent." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R035 @case:NG-158
  Scenario: A part of the other phrase stands in the text
    Given the original "The register is kept by a member."
    And the caller allows "members-book" in place of "register"
    When the rewording "The members-book is kept by a member." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R036 @NG-R031 @case:NG-150
  Scenario: Line ends in a set become spaces
    Given these original sentences, where ⏎ is a line break and ␠ a space
      | index | text |
      | 0 | Hall⏎ |
      | 1 | Closed today⏎ |
    When these rewordings are checked as one set
      | index | text |
      | 0 | Hall␠ |
      | 1 | Closed today␠ |
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the refused indexes are 0, 1
    And the texts to show are the originals

  @NG-R023 @NG-R031 @NG-R011 @case:NG-161
  Scenario: One sentence sent in two lines
    Given these original sentences
      | index | text |
      | 0 | The club could or |
      | 1 | would not pay the fee. |
    When these rewordings are checked as one set
      | index | text |
      | 0 | The club could or |
      | 1 | wouldn't pay the fee. |
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "certainty-changed"
    And the refused indexes are 1
    And the texts to show are the originals

  @NG-R023 @NG-R011 @case:NG-163
  Scenario: But in capitals after do
    Given the original "We do not change requests BUT repairs."
    When the rewording "We don't change requests BUT repairs." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "content-changed"
    And the text to show is the original

  @NG-R036 @NG-R035 @case:NG-164
  Scenario: A caller's pair inside corner brackets
    Given the original "Type 『the guest pays』 here."
    And the caller allows "visitor" in place of "guest"
    When the rewording "Type 『the visitor pays』 here." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R036 @NG-R023 @case:NG-165
  Scenario: A character reference without its semicolon
    Given the original "The label reads &quot Turnout rose 12% in May &quot."
    When the rewording "The label reads &quot Turnout rose 12 percent in May &quot." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R023 @NG-R031 @NG-R011 @case:NG-162
  Scenario: What the not belongs to stands in the next text
    Given these original sentences
      | index | text |
      | 0 | We do not change requests |
      | 1 | but repairs. |
    When these rewordings are checked as one set
      | index | text |
      | 0 | We don't change requests |
      | 1 | but repairs. |
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "content-changed"
    And the refused indexes are 0
    And the texts to show are the originals

  @NG-R023 @NG-R036 @case:NG-166
  Scenario: Two spaces after a sentence become one
    Given the original "The gate is shut.  The hall is open."
    When the rewording "The gate is shut. The hall is open." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R023 @NG-R036 @case:NG-167
  Scenario: A blank inside a sentence is lost
    Given the original "Signed by      on Monday"
    When the rewording "Signed by on Monday" is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R036 @NG-R037 @case:NG-168
  Scenario: A blank at the end is lost
    Given the original "Signed by      "
    When the rewording "Signed by" is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R036 @case:NG-169
  Scenario: A blank at the start is lost
    Given the original "      owes the club 5 dollars."
    When the rewording "owes the club 5 dollars." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R036 @case:NG-170
  Scenario: A long row after a sentence is lost
    Given the original "I agree.          Dated today."
    When the rewording "I agree. Dated today." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R036 @case:NG-171
  Scenario: A line break at the end
    Given the original "The hall opens at 9."
    When the rewording is the same text with a line break at its end
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R023 @NG-R036 @NG-R037 @case:NG-172
  Scenario: A long row at the very end is lost
    Given the original "I agree.          "
    When the rewording "I agree." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R036 @case:NG-173
  Scenario: Two line breaks at the end
    Given the original "The hall opens at 9."
    When the rewording is the same text with two line breaks at its end
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

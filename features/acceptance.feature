Feature: Harmless rewordings
  A check that refuses everything is safe and useless. Some differences must be accepted. Others keep the meaning too, but no named difference covers them. They are refused, and each such refusal is counted as a false refusal.

  @NG-R003 @NG-R036 @NG-R023 @case:NG-57
  Scenario: Rewording exactly at the length limit
    Given the original "The hall opens at 9."
    When a rewording is checked that equals the original with spaces added to a length of 70 code points
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R024 @NG-R037 @NG-R042 @case:NG-59
  Scenario: Identical text
    Given the original "The gate is locked."
    When the rewording "The gate is locked." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording
    And the result does not describe the two texts as equivalent

  @NG-R023 @NG-R036 @case:NG-60
  Scenario: Contraction of is not
    Given the original "The gate is not locked."
    When the rewording "The gate isn't locked." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R023 @case:NG-61
  Scenario: Typographic apostrophe
    Given the original "The gate isn't locked."
    When the rewording "The gate isn’t locked." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R023 @case:NG-62
  Scenario: Grouping separator removed
    Given the original "The fund holds 1,200 dollars."
    When the rewording "The fund holds 1200 dollars." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R023 @NG-R022 @case:NG-63
  Scenario: Composed and decomposed accents
    Given the original "Today Zoë chaired."
    When the rewording "Today Zoë chaired." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R024 @NG-R025 @NG-R023 @case:NG-06
  Scenario: Increased reworded as rose
    Given the original "Attendance increased 12%."
    When the rewording "Attendance rose 12%." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R025 @NG-R013 @case:NG-13
  Scenario: Time phrase moved to the front
    Given the original "Attendance increased 12% in March."
    When the rewording "In March, attendance increased 12%." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed", "sentence-structure-changed"
    And the text to show is the original

  @NG-R025 @NG-R016 @case:NG-30
  Scenario: Omits reworded as leaves out
    Given the original "The first parcel omits the weight and the second reports a zero weight."
    When the rewording "The first parcel leaves out the weight and the second reports a zero weight." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R025 @NG-R023 @case:NG-64
  Scenario: Percent sign written as a word
    Given the original "Attendance rose 12%."
    When the rewording "Attendance rose 12 percent." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R025 @NG-R023 @case:NG-65
  Scenario: Minus sign character swapped
    Given the original "The reading was -5."
    When the rewording "The reading was −5." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R025 @NG-R013 @case:NG-66
  Scenario: Change reordered with its figures intact
    Given the original "The rate fell from 8% to 6%."
    When the rewording "From 8% to 6%, the rate fell." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed", "sentence-structure-changed"
    And the text to show is the original

  @NG-R025 @NG-R013 @case:NG-67
  Scenario: Passive voice with the same roles
    Given the original "Priya approved the plan."
    When the rewording "The plan was approved by Priya." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "time-changed", "binding-changed", "content-changed"
    And the text to show is the original

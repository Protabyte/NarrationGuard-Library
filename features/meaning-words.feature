Feature: Status, negation, certainty, time, direction, scope and cause
  A rewording that reverses or changes what the sentence claims is refused.

  @NG-R012 @NG-R038 @case:NG-04
  Scenario: Unpaid becomes paid
    Given the original "Three membership fees remain unpaid."
    When the rewording "Three membership fees have been paid." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "time-changed", "status-changed", "content-changed"
    And the text to show is the original

  @NG-R010 @case:NG-05
  Scenario: May becomes will
    Given the original "Turnout may decline."
    When the rewording "Turnout will decline." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "certainty-changed"
    And the text to show is the original

  @NG-R009 @case:NG-08
  Scenario: Late becomes early
    Given the original "The seed order arrived late."
    When the rewording "The seed order arrived early." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "direction-changed"
    And the text to show is the original

  @NG-R016 @case:NG-09
  Scenario: Prefer becomes dislike
    Given the original "Members prefer the evening class."
    When the rewording "Members dislike the evening class." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R011 @case:NG-11
  Scenario: Adjective negated by prefix
    Given the original "The northern branches are profitable."
    When the rewording "The northern branches are unprofitable." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "content-changed"
    And the text to show is the original

  @NG-R012 @NG-R011 @case:NG-12
  Scenario: Approved becomes unapproved
    Given the original "The planting plan was approved."
    When the rewording "The planting plan was unapproved." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "status-changed"
    And the text to show is the original

  @NG-R012 @case:NG-17
  Scenario: Withheld total reported as shown, after a figure
    Given the original "March has 10 entries and its total is withheld."
    When the rewording "March has 10 entries and its total is shown." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "status-changed"
    And the text to show is the original

  @NG-R012 @case:NG-18
  Scenario: Withheld becomes shown
    Given the original "The score is withheld."
    When the rewording "The score is shown." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "status-changed"
    And the text to show is the original

  @NG-R012 @case:NG-19
  Scenario: Hidden becomes published
    Given the original "The address is hidden for April."
    When the rewording "The address is published for April." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "status-changed"
    And the text to show is the original

  @NG-R012 @case:NG-20
  Scenario: Latest count withheld reported as shown
    Given the original "The latest count, Jun 30, 2026, is withheld, so no trend is reported."
    When the rewording "The latest count, Jun 30, 2026, is shown, so no trend is reported." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "status-changed"
    And the text to show is the original

  @NG-R012 @case:NG-21
  Scenario: Earlier count withheld reported as available
    Given the original "The count before Jun 30, 2026 is withheld, so no trend is reported."
    When the rewording "The count before Jun 30, 2026 is available, so no trend is reported." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "status-changed"
    And the text to show is the original

  @NG-R012 @case:NG-22
  Scenario: Withheld becomes visible in a two-sentence rule
    Given the original "Each trend compares a count with the one before it. A withheld count is never compared across."
    When the rewording "Each trend compares a count with the one before it. A visible count is never compared across." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "status-changed"
    And the text to show is the original

  @NG-R012 @case:NG-23
  Scenario: Hidden numbers reported as shown
    Given the original "This upload was replaced by a correction, so its totals are hidden."
    When the rewording "This upload was replaced by a correction, so its totals are shown." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "status-changed"
    And the text to show is the original

  @NG-R011 @case:NG-28
  Scenario: Negation added
    Given the original "The score is withheld."
    When the rewording "The score is not withheld." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed"
    And the text to show is the original

  @NG-R015 @case:NG-34
  Scenario: Tense moved from present to past
    Given the original "The hall is booked."
    When the rewording "The hall was booked." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "time-changed", "content-changed"
    And the text to show is the original

  @NG-R019 @case:NG-35
  Scenario: And becomes or
    Given the original "Bring a card and a photo."
    When the rewording "Bring a card or a photo." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "scope-changed"
    And the text to show is the original

  @NG-R020 @NG-R033 @case:NG-36
  Scenario: A cause is introduced
    Given the original "Visits fell and the cafe closed."
    When the rewording "Visits fell because the cafe closed." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "scope-changed", "causal-changed"
    And the text to show is the original

  @NG-R019 @case:NG-37
  Scenario: A limiting word is dropped
    Given the original "Adult members may renew online."
    When the rewording "Members may renew online." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R016 @NG-R020 @NG-R033 @case:NG-46
  Scenario: A health guarantee is added
    Given the original "The rate fell from 8% to 6%."
    When the rewording "The rate fell from 8% to 6%, which guarantees better health." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "direction-changed", "causal-changed", "sentence-structure-changed", "content-changed"
    And the text to show is the original

  @NG-R019 @case:NG-47
  Scenario: A universal replaces a partial
    Given the original "Some beds were watered."
    When the rewording "All beds were watered." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "scope-changed"
    And the text to show is the original

  @NG-R019 @case:NG-48
  Scenario: A condition is dropped
    Given the original "Refunds apply only before Friday."
    When the rewording "Refunds apply before Friday." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "scope-changed"
    And the text to show is the original

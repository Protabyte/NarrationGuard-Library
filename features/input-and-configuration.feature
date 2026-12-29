Feature: Input limits and caller vocabulary
  Unusable input is refused. A caller can declare replacements but cannot switch off a protected check.

  @NG-R002 @case:NG-55
  Scenario: Empty rewording
    Given the original "The gate is locked."
    When the rewording "" is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "input-invalid"
    And the text to show is the original

  @NG-R002 @case:NG-56
  Scenario: Rewording of spaces only
    Given the original "The gate is locked."
    When the rewording "   " is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "input-invalid"
    And the text to show is the original

  @NG-R003 @NG-R037 @case:NG-58
  Scenario: Rewording one over the length limit
    Given the original "The hall opens at 9."
    When a rewording is checked that equals the original with spaces added to a length of 71 code points
    Then the verdict is "refused"
    And the reasons are, in this order, "too-long", "content-changed"
    And the text to show is the original

  @NG-R035 @NG-R042 @case:NG-78
  Scenario: A caller-listed synonym is honoured
    Given the original "Attendance rose 12%."
    And the caller allows "turnout" in place of "attendance"
    When the rewording "Turnout rose 12%." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R035 @NG-R042 @case:NG-79
  Scenario: A caller cannot declare two figures equal
    Given the original "Attendance rose 12%."
    And the caller allows "21" in place of "12"
    When the rewording "Attendance rose 21%." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "configuration-invalid"
    And the text to show is the original

  @NG-R035 @case:NG-80
  Scenario: A caller cannot declare a word equal to its negation
    Given the original "The gate is locked."
    And the caller allows "not locked" in place of "locked"
    When the rewording "The gate is not locked." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "configuration-invalid"
    And the text to show is the original

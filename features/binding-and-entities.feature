Feature: Who and what each item belongs to
  The same words in other places can say something else. Names and roles stay where they were.

  @NG-R014 @case:NG-01
  Scenario: Lender and borrower swapped
    Given the original "Priya lent Marco 20 dollars."
    When the rewording "Marco lent Priya 20 dollars." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed"
    And the text to show is the original

  @NG-R013 @NG-R036 @case:NG-02
  Scenario: Two figures swapped between items
    Given the original "Seeds were 50 and bulbs were 80."
    When the rewording "Bulbs were 50 and seeds were 80." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed"
    And the text to show is the original

  @NG-R013 @case:NG-14
  Scenario: Treatments exchanged between two fields
    Given the original "A missing weight stays blank, and missing counts default to zero."
    When the rewording "Missing counts stay blank, and a missing weight defaults to zero." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed", "content-changed"
    And the text to show is the original

  @NG-R013 @case:NG-15
  Scenario: Two outcomes exchanged between two subjects
    Given the original "The weight stays blank and the counts become zero."
    When the rewording "The counts stay blank and the weight becomes zero." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed", "content-changed"
    And the text to show is the original

  @NG-R013 @case:NG-16
  Scenario: Passive treatments exchanged
    Given the original "The weight is kept as missing and the count is set to zero."
    When the rewording "The count is kept as missing and the weight is set to zero." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed"
    And the text to show is the original

  @NG-R013 @case:NG-24
  Scenario: Missing and zero exchanged
    Given the original "The first parcel has a missing weight and the second reports a zero weight."
    When the rewording "The first parcel has a zero weight and the second reports a missing weight." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed"
    And the text to show is the original

  @NG-R013 @NG-R015 @NG-R036 @case:NG-26
  Scenario: Month names exchanged
    Given the original "January has 10 entries and is withheld; February has 11 entries and sums to 16.24."
    When the rewording "February has 10 entries and is withheld; January has 11 entries and sums to 16.24." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed"
    And the text to show is the original

  @NG-R014 @case:NG-38
  Scenario: Origin and destination exchanged
    Given the original "Stock moved from Annex to Depot."
    When the rewording "Stock moved from Depot to Annex." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed"
    And the text to show is the original

  @NG-R014 @case:NG-39
  Scenario: Lower-case roles exchanged
    Given the original "The tenant owes the landlord."
    When the rewording "The landlord owes the tenant." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed"
    And the text to show is the original

  @NG-R021 @NG-R022 @case:NG-40
  Scenario: Accented name altered
    Given the original "Today Zoë chaired the meeting."
    When the rewording "Today Zoé chaired the meeting." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "entity-changed"
    And the text to show is the original

  @NG-R021 @NG-R022 @case:NG-41
  Scenario: Name in another script replaced
    Given the original "The award went to Анна."
    When the rewording "The award went to Борис." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "unsupported-characters"
    And the text to show is the original

  @NG-R022 @case:NG-42
  Scenario: Text in another script appended
    Given the original "The hall is open."
    When the rewording "The hall is open 禁止入内" is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "unsupported-characters", "sentence-structure-changed"
    And the text to show is the original

  @NG-R021 @case:NG-54
  Scenario: A proper name removed
    Given the original "The order was signed by Ines Moreau."
    When the rewording "The order was signed." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "entity-changed", "content-changed"
    And the text to show is the original

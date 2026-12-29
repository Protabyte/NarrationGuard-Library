Feature: Figures, units, currency and comparison signs
  A figure comes back as written, with the same sign, precision, unit and currency. The check never derives or confirms a figure of its own.

  @NG-R008 @case:NG-03
  Scenario: Currency symbol changed
    Given the original "Ticket sales were $500."
    When the rewording "Ticket sales were €500." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R007 @case:NG-10
  Scenario: Figure changed
    Given the original "Attendance increased 12%."
    When the rewording "Attendance increased 21%." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R007 @NG-R016 @case:NG-25
  Scenario: Blank becomes zero
    Given the original "A missing weight is read as blank."
    When the rewording "A missing weight is read as zero." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed", "status-changed"
    And the text to show is the original

  @NG-R007 @case:NG-27
  Scenario: Decimal digits transposed
    Given the original "February has 11 entries and sums to 16.24."
    When the rewording "February has 11 entries and sums to 16.42." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R007 @case:NG-31
  Scenario: Sign written with a dash is dropped
    Given the original "The balance is –5."
    When the rewording "The balance is 5." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R008 @case:NG-32
  Scenario: Weight unit changed
    Given the original "The parcel weighs 5 kg."
    When the rewording "The parcel weighs 5 lb." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R008 @case:NG-33
  Scenario: Length unit changed
    Given the original "The bed is 10 metres long."
    When the rewording "The bed is 10 feet long." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R008 @case:NG-43
  Scenario: Two points written as two percent
    Given the original "The rate fell 2 percentage points, from 8% to 6%."
    When the rewording "The rate fell 2%, from 8% to 6%." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R007 @case:NG-44
  Scenario: A derived figure is added
    Given the original "The rate fell from 8% to 6%."
    When the rewording "The rate fell 25%, from 8% to 6%." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed", "sentence-structure-changed"
    And the text to show is the original

  @NG-R013 @NG-R009 @case:NG-45
  Scenario: The two ends of a change exchanged
    Given the original "The rate went from 8% to 6%."
    When the rewording "The rate went from 6% to 8%." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed"
    And the text to show is the original

  @NG-R008 @case:NG-52
  Scenario: Currency symbol written as a code
    Given the original "The fee is $5."
    When the rewording "The fee is 5 USD." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R007 @case:NG-53
  Scenario: Precision dropped
    Given the original "The reading was 5.0 litres."
    When the rewording "The reading was 5 litres." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R008 @case:NG-81
  Scenario: A comparison sign is reversed
    Given the original "Parcels of ≤ 5 kg are free."
    When the rewording "Parcels of ≥ 5 kg are free." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

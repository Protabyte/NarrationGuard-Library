# Proposed scenarios, contract 0.2-draft. Synthetic data. Not reviewed.
Feature: Conditions of the named differences
  Readers who had not seen the answers tried to break the rules. Each scenario holds one thing they found.

  @NG-R023 @NG-R011 @case:NG-84
  Scenario: A contraction moves the negation
    Given the original "The advice is not to travel in May."
    When the rewording "The advice isn't to travel in May." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "content-changed"
    And the text to show is the original

  @NG-R023 @case:NG-85
  Scenario: A contraction that keeps the meaning
    Given the original "Two members did not pay."
    When the rewording "Two members didn't pay." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R023 @NG-R018 @NG-R038 @case:NG-86
  Scenario: Words move to another line
    Given the original, where ⏎ is a line break, "Pay by card only⏎in May cash is accepted."
    When the rewording "Pay by card only in May⏎cash is accepted." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R007 @NG-R038 @case:NG-87
  Scenario: Two numbers become one grouped number
    Given the original "In hall 1 200 members paid."
    When a rewording is checked that has U+202F in place of the space between 1 and 200
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R007 @case:NG-88
  Scenario: A list of numbers becomes one number
    Given the original "See notes 12,134."
    When the rewording "See notes 12134." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R036 @NG-R005 @case:NG-89
  Scenario: The apostrophe in an email address changes
    Given the original "Write to o'neil@example.org."
    When the rewording "Write to o’neil@example.org." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "sensitive-text", "content-changed"
    And the text to show is the original

  @NG-R036 @NG-R004 @case:NG-90
  Scenario: The number in a link changes its form
    Given the original "The form is at https://example.org/item/1200."
    When the rewording "The form is at https://example.org/item/1,200." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "link-or-markup", "content-changed"
    And the text to show is the original

  @NG-R035 @NG-R021 @case:NG-91
  Scenario: A caller's pair would replace a name
    Given the original "The fee was paid by Mr. Price."
    And the caller allows "cost" in place of "price"
    When the rewording "The fee was paid by Mr. Cost." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R035 @NG-R014 @case:NG-92
  Scenario: A caller's pair would hide exchanged roles
    Given the original "A client is a customer who signed."
    And the caller allows "customer" in place of "client"
    When the rewording "A customer is a client who signed." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "binding-changed"
    And the text to show is the original

  @NG-R035 @NG-R042 @case:NG-93
  Scenario: A caller's pair holds a month in lower case
    Given the original "The march was quiet."
    And the caller allows "rally" in place of "march"
    When the rewording "The rally was quiet." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "configuration-invalid"
    And the text to show is the original

  @NG-R007 @NG-R038 @case:NG-94
  Scenario: A sign becomes a dash
    Given the original "The balance is -5."
    When the rewording "The balance is - 5." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed", "sentence-structure-changed"
    And the text to show is the original

  @NG-R018 @NG-R038 @case:NG-95
  Scenario: One of two colons is dropped
    Given the original "Note: doors open at 5:30."
    When the rewording "Note doors open at 5:30." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "sentence-structure-changed"
    And the text to show is the original

  @NG-R023 @NG-R009 @case:NG-96
  Scenario: A verb of increase without a percent figure
    Given the original "The sun rose 12 minutes late."
    When the rewording "The sun increased 12 minutes late." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "direction-changed"
    And the text to show is the original

  @NG-R018 @NG-R023 @case:NG-97
  Scenario: A closing quotation mark changes its form
    Given the original "The ‘members’ list is open."
    When the rewording "The ‘members' list is open." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "sentence-structure-changed"
    And the text to show is the original

  @NG-R011 @NG-R038 @case:NG-98
  Scenario: A negation in capitals is added
    Given the original "The gate is locked."
    When the rewording "The gate is NOT locked." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed"
    And the text to show is the original

  @NG-R023 @NG-R008 @case:NG-99
  Scenario: A range is read as a negative number
    Given the original "See pages 10 -15."
    When the rewording "See pages 10 −15." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R039 @NG-R035 @case:NG-102
  Scenario: A refused configuration stops every other check
    Given the original "The gate is locked."
    And the caller allows "ajar" in place of "open"
    When the rewording "" is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "configuration-invalid"
    And the text to show is the original

  @NG-R023 @case:NG-103
  Scenario: A grouped amount after a currency symbol
    Given the original "The fee is $1,200."
    When the rewording "The fee is $1200." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R035 @NG-R014 @case:NG-104
  Scenario: Roles change places through a singular and a plural
    Given the original "A guest may bring visitors."
    And the caller allows "visitor" in place of "guest"
    And the caller allows "visitors" in place of "guests"
    When the rewording "A visitor may bring guests." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R035 @NG-R016 @case:NG-106
  Scenario: A quoted word is replaced
    Given the original "Enter the code word “guest”."
    And the caller allows "visitor" in place of "guest"
    When the rewording "Enter the code word “visitor”." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R011 @case:NG-107
  Scenario: A contraction takes the negation from what follows
    Given the original "The club closed, as it did not long ago."
    When the rewording "The club closed, as it didn't long ago." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "time-changed"
    And the text to show is the original

  @NG-R023 @NG-R009 @case:NG-108
  Scenario: A slope is no decrease
    Given the original "The path fell 12% from the gate."
    When the rewording "The path decreased 12% from the gate." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "direction-changed"
    And the text to show is the original

  @NG-R023 @NG-R038 @case:NG-109
  Scenario: Indents are lost
    Given the original, where ⏎ is a line break, "Bring one:⏎  a map⏎  a phone⏎water"
    When the rewording "Bring one:⏎a map⏎a phone⏎water" is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R007 @case:NG-110
  Scenario: The option of a command becomes a negative number
    Given the original "Use kill -9 to stop it."
    When the rewording "Use kill −9 to stop it." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "quantity-changed"
    And the text to show is the original

  @NG-R011 @NG-R038 @case:NG-111
  Scenario: A contraction adds a negation
    Given the original "The gate is open."
    When the rewording "The gate isn't open." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "content-changed"
    And the text to show is the original

  @NG-R035 @NG-R014 @case:NG-112
  Scenario: The other phrase of a caller's pair stands after a prefix
    Given the original "The tenant is a non-resident."
    And the caller allows "resident" in place of "tenant"
    When the rewording "The resident is a non-resident." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R011 @case:NG-113
  Scenario: A contraction takes the negation from a reason
    Given the original "Things are as they are not due to luck but due to work."
    When the rewording "Things are as they aren't due to luck but due to work." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "negation-changed", "content-changed"
    And the text to show is the original

  @NG-R035 @NG-R016 @case:NG-114
  Scenario: A word in backticks is replaced
    Given the original "Set the role to `guest`."
    And the caller allows "visitor" in place of "guest"
    When the rewording "Set the role to `visitor`." is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @NG-R038 @case:NG-115
  Scenario: A value moves to another column
    Given the original, where ⏎ is a line break, "Room   Open   Closed⏎Hall          9"
    When the rewording "Room   Open   Closed⏎Hall   9" is checked
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the text to show is the original

  @NG-R023 @case:NG-116
  Scenario: A minus after the first word of a sentence
    Given the original "At -5 the pipes freeze."
    When the rewording "At −5 the pipes freeze." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R023 @NG-R035 @case:NG-117
  Scenario: A caller's pair and T8 together
    Given the original "Attendance rose 12%."
    And the caller allows "turnout" in place of "attendance"
    When the rewording "Turnout increased 12%." is checked
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the text to show is the rewording

  @NG-R039 @NG-R031 @case:NG-100
  Scenario: An empty sentence does not stop the check of the others
    Given these original sentences
      | index | text |
      | 0 | The gate is locked. |
      | 1 | Turnout may decline. |
    When these rewordings are checked as one set
      | index | text |
      | 0 |  |
      | 1 | Turnout will decline. |
    Then the verdict is "refused"
    And the reasons are, in this order, "input-invalid", "certainty-changed"
    And the refused indexes are 0, 1
    And the texts to show are the originals

  @NG-R043 @NG-R039 @case:NG-101
  Scenario: A set without any sentence
    Given a set without any original
    When it is checked as one set, without any rewording
    Then the verdict is "refused"
    And the reasons are, in this order, "input-invalid"
    And the refused indexes are none
    And the texts to show are the originals

  @NG-R035 @NG-R014 @NG-R031 @case:NG-105
  Scenario: Roles change places between the sentences of a set
    Given these original sentences
      | index | text |
      | 0 | The client pays the fee. |
      | 1 | The customer signs the form. |
    And the caller allows "customer" in place of "client"
    When these rewordings are checked as one set
      | index | text |
      | 0 | The customer pays the fee. |
      | 1 | The client signs the form. |
    Then the verdict is "refused"
    And the reasons are, in this order, "content-changed"
    And the refused indexes are 0, 1
    And the texts to show are the originals

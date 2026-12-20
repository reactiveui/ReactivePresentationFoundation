# Spell checking

`SpellCheck.IsEnabled="True"` on a `TextBox` or a `RichTextBox` underlines misspelled words with a red wavy line, and the default context menu offers
suggestions and "Ignore All", as in WPF. WPF uses the spell checking service of Windows. RPF has no such service on Linux, so it ships a
managed spell checker (no native code, Native AOT and trimming compatible) that reads Hunspell dictionaries. On Windows and macOS the platform speller is used first (see Platform spell checkers).

The showcase's **Rich report editor → Spelling example** opens plain and rich text editors with a misspelled sentence.
It exposes the first suggestion, correction, ignore, reset, direction, **Try photo** and **Try similar letters** actions, and leaves the editors available for typing and
the default context menu. Suggestions depend on the platform dictionary; a language without one reports no errors.
The Fedora 45 headless smoke uses an isolated Hunspell dictionary and checks both editors' detection,
suggestions, correction, ignore, reset, start-of-word input conversion of `photo` to `foto`, whole-word output
conversion of the `dog` suggestion to `doggy`, an overlapping-pattern lookup, a supplementary-character suggestion,
a related-letter suggestion and an ordinary correction with a large related-character group.
The WPF showcase cross-built; Windows runtime and visual comparison have not been verified for this example.

## What is checked

- A word is a run of letters, digits and combining marks. An apostrophe (`'` or `’`) and the `WORDCHARS` of the dictionary join the letters on both
  of their sides into one word. A hyphen splits words.
- A word that contains a digit, a single letter, and a word that belongs to an address (`user@host`, `a/b`, `www.example.com`) are not checked.
- The language of a word is the language of the `TextBox` (`FrameworkElement.Language`), and for a `RichTextBox` the language of the run the word
  starts in (`Run.Language`, inherited from the paragraph, the document and the box).
- A language that has no dictionary is not checked, as in WPF for a language without a speller. Nothing is flagged and nothing is underlined.
- Checking is incremental. A text change marks the edited words dirty (the text is compared with the text the errors belong to, errors behind the edit
  move by the change of length) and a dispatcher operation of priority `Background` checks them and redraws. Typing is never blocked by the check.
  The members that report errors (`GetSpellingError`, `GetNextSpellingErrorCharacterIndex`, ...) first check what is still dirty, so they always
  answer for the current text. Word results are cached per language until the dictionaries, the ignore list or the custom dictionaries change.

## Platform spell checkers

On Windows the text controls use the Windows spell checking service (`ISpellCheckerFactory`, `ISpellChecker`, `IEnumSpellingError`, `ISpellingError`, `IUserDictionariesRegistrar`), and on macOS `NSSpellChecker`, before the
Hunspell dictionaries. A language the platform cannot check falls back to Hunspell (and a language neither can check is not checked). The platform host installs the backend
in `PresentationRuntime.SpellCheckBackendFactory` (`WindowsWpfBootstrap.Initialize` and `MacWpfBootstrap.Initialize` do; an application can install its own `ISpellCheckBackendFactory`). Each control with
spell checking gets its own backend (a Windows `ISpellChecker` per language; a macOS spell document), and releases it when spell checking is turned off.

Windows, as in WPF `WinRTSpellerInterop`: a word is clean when `ComprehensiveCheck` reports no error whose corrective action is not none; the suggestions are the `Suggest` results for
an error that asks for suggestions and the replacement of an automatic correction; a deletion has none. A custom dictionary is written to a temporary UTF-16 `.dic` file (with the byte order mark the service needs) and registered with
`IUserDictionariesRegistrar` for the language of its `#LID` line (a dictionary without one is registered for every language that has a checker); it is unregistered and the file deleted when the dictionary leaves
`SpellCheck.CustomDictionaries`, or the control stops spell checking. The service is called through function pointers of the COM tables (no runtime COM marshalling), so it works with Native AOT.
The retries of WPF's `RetryHelper` are ported. `IsSupported`, `CreateSpellChecker`, `RegisterUserDictionary` and `UnregisterUserDictionary` are tried up to three times, and the service object is created
again before each further attempt. A check, a check with its suggestions, and `Ignore` are tried up to three times, and the `ISpellChecker` is created again through the service (with the same retries) before each
further attempt. As in WPF, a failure while the errors or the suggestions of a check are read retries the whole check, and the first `ISpellChecker` of a language is created without retries. Only the failures
that WPF retries are retried: those whose `HRESULT` the runtime raises as `COMException` or `UnauthorizedAccessException` (`Marshal.GetExceptionForHR`; the exception is made only for a failed call, so a call
that succeeds allocates nothing). Deviations: where WPF throws (a failure that is not retried, the last failed attempt, or a service object that cannot be created again), RPF reports no error and no
suggestion; an `ISpellChecker` that cannot be created again leaves the language to the Hunspell dictionaries; and the words ignored with "Ignore All" are passed to an `ISpellChecker` that is created again
(WPF keeps its own list and never calls `ISpellChecker.Ignore`). The retries are tested on Linux against a fake service that fails on request; they have not run against the Windows service.

macOS: the IETF tag is mapped to a language of `NSSpellChecker.availableLanguages` (the same tag, then the tag without its last parts, then the first language of the same primary language). A word is correct when
`checkSpellingOfString` finds no misspelling in it, the suggestions are `guessesForWordRange`, and `ignoreWord` and the words of custom dictionaries are held in the spell document of the control
(`setIgnoredWords`), which is closed with the control. Deviation from the plan to use `learnWord:`: that call changes the user's own dictionary for every application and does not go away with the control. A custom dictionary that is
limited to a language with `#LID` is not given to the spell document, which ignores words in every language; the control checks it by language itself.

## Where dictionaries come from

A dictionary is a pair of Hunspell files: `<name>.aff` (rules) and `<name>.dic` (word list). For the language `en-US` RPF looks for the name `en_US`,
`en-US`, `en`, and then any `en_*`, in this order of sources:

1. Dictionaries registered by the application with `RPF.Text.SpellCheckDictionaries.Register` (below).
2. Directories added with `SpellCheckDictionaries.AddSearchDirectory`.
3. The directories of the platform:
   - Linux: `~/.local/share/hunspell`, every directory of `$XDG_DATA_DIRS` (default `/usr/local/share:/usr/share`) plus `/hunspell`, `/usr/share/myspell`,
     `/usr/share/myspell/dicts`.
   - macOS: `~/Library/Spelling`, `/Library/Spelling`.
   - Windows: none. An application supplies its dictionaries.

A dictionary file for the spelling before a reform is named `<name>_OLDSPELL` (`de_DE_OLDSPELL.dic`).

### RPF addition: `RPF.Text.SpellCheckDictionaries`

WPF has no equivalent. The class exists because Windows has no Hunspell dictionaries to find, and so tests and applications can supply their own.

```csharp
using RPF.Text;

SpellCheckDictionaries.Register(new CultureInfo("en-US"), affixStream, dictionaryStream);          // both streams are read before it returns
SpellCheckDictionaries.Register(new CultureInfo("de-DE"), affix, words, SpellingReform.Prereform); // a dictionary of the old spelling
SpellCheckDictionaries.AddSearchDirectory(@"C:\MyApp\dictionaries");                              // en_US.aff, en_US.dic, ...
SpellCheckDictionaries.Unregister(new CultureInfo("en-US"));
SpellCheckDictionaries.Clear();
```

A dictionary registered for a neutral culture (`en`) serves the regional cultures that have none of their own. Registering or removing a dictionary
rechecks every enabled control on its next query or background check.

## Hunspell features

Supported: UTF-8 and every encoding `Encoding.GetEncoding` has without the code pages provider (in practice UTF-8 and ISO-8859-1; a dictionary that
asks for another encoding is skipped, so its language is not checked); `FLAG` (`UTF-8`, `long`, `num`); prefixes and suffixes with their conditions,
strip and add texts, the cross product, two stacked affixes of one kind (see Stacked affixes); `FORBIDDENWORD`; `KEEPCASE`; `NEEDAFFIX`/`PSEUDOROOT`;
`ONLYINCOMPOUND`; `NOSUGGEST`; `CIRCUMFIX`; `COMPLEXPREFIXES`; the compound options (see Compound words); `WORDCHARS`; `TRY`; `KEY`; `REP`
(with `^` and `$` anchors and `_` for a space); `LANG` for the casing rules of Turkic languages.

`ICONV` applies input conversions before lookup and suggestion generation. The tested rules use the last duplicate
pattern and do not recursively convert replacements or suggestion candidates. Selected ASCII cases were checked
against Hunspell 1.7.2; malformed tables and broader dictionary compatibility remain unverified.

`OCONV` applies output conversions after suggestions are selected and capitalized. The tested cases cover overlapping
patterns, non-recursive replacements, and distinct suggestions that convert to the same output; those duplicate outputs
are retained as in the tested Hunspell 1.7.2 cases. Both conversion types support leading and trailing underscore
context markers; when multiple variants match, whole-word, end-of-word, start-of-word and unanchored forms take
precedence in that order. A selected pattern without an applicable variant does not fall back to a shorter pattern.
The ordered prefix search follows tested Hunspell 1.7.2 behavior, which can leave a shorter matching pattern unused:
with `a→x`, `ab→y`, `f→z`, both leave `ac` unchanged. For valid UTF-8 patterns, RPF uses Unicode scalar order,
which matches encoded byte order, including tested supplementary characters. Other encodings use UTF-16 ordinal order;
malformed text and other encoding-dependent cases remain unverified.

Capitalisation follows Hunspell: a capitalised or all-capitals form of a lower-case entry is correct; the reverse is not (`Paris` does not make `paris`
correct; `NASA` does not make `Nasa` correct); a `KEEPCASE` word is only correct as it is written.

`MAP` related-letter groups support tested single-character and parenthesized multi-character alternatives, including
substitutions at several positions. Search is bounded to 6,000 states and input and candidate lengths of 256 UTF-16
units. Its lookup budget is separate from the ordinary suggestion stages, so a large related-character group does not
exhaust their lookups; complex tables, ranking and malformed-table behavior remain incomplete or unverified.

`BREAK`: a word that is not in the list is broken at the patterns of the file and every part is checked as a word of its own, as Hunspell does. A pattern `^x`
cuts `x` from the start of the word, `x$` from its end, and any other pattern splits the word at its first occurrence. Without a `BREAK` line the patterns are `-`, `^-` and `-$`;
`BREAK 0` turns breaking off; a word with ten or more break points is not broken. A word that is forbidden is never broken. RPF splits text at hyphens before it
checks words, so a hyphenated word only reaches the dictionary when the dictionary lists `-` in `WORDCHARS`.

`COMPOUNDRULE`: a word is correct when it can be cut into at least two parts, each at least `COMPOUNDMIN` long, that are words of the list and whose flags follow a rule
in order. A rule is a sequence of flags, each optionally followed by `*` (any number of times, also none) or `?` (once or not at all); flags of the formats `long` and `num` are written
in parentheses, such as `(aa)(bb)*`. A part with `ONLYINCOMPOUND` is allowed. As the manual says, a `COMPOUNDRULE` only handles the suffixation of the last part: the last part may be a word with
suffixes (the flag of the rule is on the stem, no prefix is allowed), and the other parts are words of the list without affixes. `COMPOUNDRULE` works independently of the compound flags below.
The ordinal-number example of the manual (`1st`, `2nd`, `11th`, `22nd`, `1000122nd`) is covered by a test that uses letters in place of digits, because words with digits are not checked; the exact `en_US` dictionary was not available.

`PHONE`: the table turns a word into a code of its sound as the Aspell algorithm that Hunspell uses does (letters, `(abc)` classes, `-` look-ahead, `<`, `^`, `$`, priorities, `_` for no code).
See Suggestions for how the code is used.

Homonym entries of the word list (the same word on several lines with different flags) are merged.

### Stacked affixes

A word is read as `[prefix] stem [suffix] [suffix]`: one prefix and up to two suffixes, or, with `COMPLEXPREFIXES`, up to two prefixes and one suffix. The continuation flags after the slash of an
affix serve two purposes. They name the affixes that may follow it: the second suffix (or second prefix) has to be listed in the continuation flags of the first one (`SFX X 0 able/Y .` lets
class `Y` follow `able`), and a prefix (or suffix) of the other kind is licensed by the continuation flags of the suffix (or prefix) it is used with, even when the stem has no flag for it
(`SFX R 0 able/PS .` allows the prefix `P` only on words that have `able`). And they carry the option flags below. The stem has to carry the flag of the innermost affix of each kind (or the
affix of the other kind has to license it), and prefixes and suffixes combine only when both of their classes allow the cross product.

- `CIRCUMFIX`: an affix that has the flag is only correct together with an affix of the other kind that has it, and the other way round (the Hungarian `leg-` ... `-obb` superlative of the manual works).
- `NEEDAFFIX`: a stem with the flag is only correct with an affix that has no `NEEDAFFIX` flag of its own; an affix with the flag is only correct together with another affix.
- `ONLYINCOMPOUND` on an affix: the affix is only used inside a compound word. `ONLYINCOMPOUND` on a stem stops the stem from standing alone without an affix.
- `COMPLEXPREFIXES`: two stacked prefixes, one suffix.

### Compound words

`COMPOUNDFLAG`, `COMPOUNDBEGIN`, `COMPOUNDMIDDLE`, `COMPOUNDEND` (also `COMPOUNDLAST`), `COMPOUNDMIN`, `COMPOUNDWORDMAX`, `COMPOUNDPERMITFLAG`, `COMPOUNDFORBIDFLAG`, `COMPOUNDROOT`, `FORCEUCASE`,
`CHECKCOMPOUNDDUP`, `CHECKCOMPOUNDREP`, `CHECKCOMPOUNDCASE`, `CHECKCOMPOUNDTRIPLE`, `SIMPLIFIEDTRIPLE` and `CHECKCOMPOUNDPATTERN` are read.

- A compound word has at least two parts, each at least `COMPOUNDMIN` long (default 3). A part is a word of the list, or a word with affixes. The first part needs `COMPOUNDFLAG` or `COMPOUNDBEGIN`,
  the middle parts `COMPOUNDFLAG` or `COMPOUNDMIDDLE`, the last part `COMPOUNDFLAG` or `COMPOUNDEND`; the flag can be on the stem or in the continuation flags of an affix of the part.
- A prefix is allowed on the first part and a suffix on the last part. An affix with `COMPOUNDPERMITFLAG` may be used on any part. An affix with `COMPOUNDFORBIDFLAG` is not allowed in a compound
  word, and a word with the flag can only be the last part.
- `COMPOUNDWORDMAX` limits the number of words, and a stem with `COMPOUNDROOT` counts as two. Without it the number of parts is not limited. RPF bounds the work for one word at 20,000 tried splits
  (a deviation; Hunspell has no such bound), after which the word is not a compound word.
- `FORCEUCASE`: a compound word whose last part has the flag is only correct when the input word started with a capital letter (`Foostraat` and `FOOSTRAAT`, not `foostraat`).
- `CHECKCOMPOUNDDUP` forbids the same stem twice in a row. `CHECKCOMPOUNDCASE` forbids a capital letter on either side of a part boundary, except next to a hyphen. `CHECKCOMPOUNDTRIPLE` forbids three
  equal letters at a boundary (UTF-16 code units, so no supplementary characters); `SIMPLIFIEDTRIPLE` accepts the form that writes the letter twice (`Schiffahrt`). `CHECKCOMPOUNDREP` forbids a compound
  word when applying one `REP` replacement to it gives a word that is correct on its own.
- `CHECKCOMPOUNDPATTERN end[/flag] begin[/flag] [replacement]` forbids a part that ends with `end` (and has the flag on its stem) followed by a part that starts with `begin`. The end text `0` limits the pattern
  to a first part without an affix. With a replacement, the word in which the replacement stands for `end` and `begin` is correct and the plain form is not (`o b z`: `fozar`, not `foobar`).
- `COMPOUNDSYLLABLE max vowels` and `SYLLABLENUM flags`: a compound word that has more words than `COMPOUNDWORDMAX` allows is still correct while its syllables, the vowels of the second field, do not
  exceed the first field (`0` turns the rule off). As the Hunspell 1.7.2 binary was observed to: for most languages only the last part counts, and a last part with a suffix counts no syllable. For Hungarian
  (`LANG hu`, `hu_HU`) every part counts; a suffix that allows no further affix does not count the vowels it adds; a last part without an affix whose stem has the flag `I` and not `J` counts one less.
  `SYLLABLENUM` works as a switch (the flags it lists are not read) and only for Hungarian: a suffix of the class `c` counts two more, one of the class `J` one more, and one of the class `I` one more when the
  stem has `J`. The cases of the tests were compared with `hunspell -l`; the rules come from those observations, not from the Hunspell sources, so a Hungarian dictionary can still be judged differently
  in cases the tests do not cover.
- `COMPOUNDMORESUFFIXES`: a part of a compound word may have two suffixes (with `COMPLEXPREFIXES`, two prefixes). Without the option a part has at most one, while a word of its own keeps two.
- `FULLSTRIP`: a rule may be used on a word that is only its added text, so that the stem is the text it strips; without the option the stem has to keep at least one character of the word. Both were written from the hunspell(5) manual.

The German compounding example of the manual (with the decapitalizing prefixes reduced to the letters A and C) is covered by a test with the accepted and rejected words of the manual, except the forms
that end with a hyphen, because the text splitter does not pass a trailing hyphen to the dictionary.



## Suggestions

Suggestions are made in this order, as the Hunspell 1.7.2 binary was observed to: capitalisation variants, then the edits, each found word in the order the edit makes it: `REP` replacements (pattern by
pattern, from the start of the word), `MAP` related letters, two neighbours swapped (and both pairs of a word of four or five letters), two letters two to four places apart swapped, a letter replaced by its
capital or a key next to it (`KEY`), a letter removed (from the end), a letter of `TRY` added (letter by letter, from the end), a letter moved two to four places, a letter replaced by a letter of `TRY`
(letter by letter, from the end), a doubled pair of letters written once (`xabab` to `xab`), and the word split into two words. Then the words of the list whose `PHONE` code equals that of the misspelled
word (only with a `PHONE` table), the words of the list within two edits, and, when fewer suggestions than the limit were found, the words found by n-gram similarity (see below). These
similar words are left out when a `REP` replacement or a `MAP` related letter led to a suggestion. The work for one word is capped (up to 6,000
related-character lookups, 6,000 other lookups, and 400,000 words compared) and at most ten suggestions are returned. The suggestions take the capitalisation of the misspelled word.

### Compound word suggestions

In a dictionary with compound words the edits above accept words of the list and their affixed forms only. A second pass then runs the same edits and accepts compound words only (the two words of a split
must both be compound words); its suggestions follow those of the first pass. The second pass is skipped when a `REP` replacement or a `MAP` related letter led to a suggestion, when `MAXCPDSUGS` is `0`, or
when the first pass found ten suggestions. `MAXCPDSUGS` (default 3; a negative value keeps the default) is checked before each kind of edit, so the kind that reaches it can add more. When the second pass
found a compound word, the phonetic, edit-distance and n-gram words are left out. These rules and the order were compared with `hunspell -a` on the cases of the tests; Hunspell's default `KEY` rows
(`qwertyuiop|asdfghjkl|zxcvbnm`) are not used when the affix file has none, and RPF keeps its default `TRY` characters, which Hunspell does not have.

### N-gram suggestions

The roots of the list are scanned once. Each root up to half the length of the misspelled word (plus two letters) longer or shorter is scored: the number of letter sequences of one to four letters of the misspelled
word (ignoring case) that the root contains, less the difference in length. A fixed-size list keeps the best `MAXNGRAMSUGS` roots (default 4, `0` turns n-gram suggestions off), without an allocation for a root.
A root is similar enough when its score is at least `(10 - MAXDIFF) / 20` of the best possible score of the word (`MAXDIFF` default 5; `10` accepts every root). The best root is suggested even when it
is not similar enough, unless `ONLYMAXDIFF` is set. Roots with `NOSUGGEST` or `NONGRAMSUGGEST`, forbidden roots and roots that need an affix are left out. The scan stops after 400,000 roots.
The scoring is RPF's own, written from the description of the option in the manual; it does not reproduce the scores of Hunspell, so the order and the choice of the n-gram suggestions can differ from Hunspell. Only roots are
suggested, not their affixed forms.

## Custom dictionaries

`SpellCheck.CustomDictionaries` takes `Uri` values: local or relative paths, UNC paths and pack URIs. Adding a location that is already in the
collection leaves it as it is; `Insert` of such a location throws `ArgumentException`; other locations (`http:`) throw `NotSupportedException`; null throws
`ArgumentException`. Every change of the collection makes the control read its dictionaries again. A file that does not exist or cannot be read is
skipped. Relative paths and the pack URIs `pack://application:,,,/file.lex` (content files) and `pack://application:,,,/Assembly;component/file.lex`
(resources) are resolved with `Application.GetContentStream` and `GetResourceStream`.

A lexicon (`.lex`) file holds one word on each line. Its first line can be `#LID nnnn`, a locale identifier (`1033` is English); the file then only applies
to the language of that locale, whatever the region. When the locale identifier is not known on the system, the file applies to every language. The file is read
as UTF-8, or UTF-16 or UTF-8 with a byte order mark. The words follow the capitalisation rules above (a lower-case word also accepts its capitalised and
capital forms).

## WPF behaviour that is matched

- `TextBox.GetSpellingError(int)`, `GetSpellingErrorStart`, `GetSpellingErrorLength`, `GetNextSpellingErrorCharacterIndex` and the `RichTextBox` methods
  `GetSpellingError(TextPointer)`, `GetSpellingErrorRange`, `GetNextSpellingErrorPosition` work as WPF defines them: the error is the one that contains the character
  the index (or the position and its `LogicalDirection`) points at; a forward search includes the error that contains the character; argument checks throw
  `ArgumentOutOfRangeException` (`TextBox`) and `ArgumentException`/`ArgumentNullException` (`RichTextBox`, for a null position or a position of another document).
- `SpellingError.Suggestions`, `Correct` and `IgnoreAll`. `Correct` replaces the word as one undo unit and puts the caret behind it. `IgnoreAll` is case-insensitive and
  lasts as long as spell checking stays enabled on the control; disabling it clears errors and ignored words.
- `EditingCommands.CorrectSpellingError` and `IgnoreSpellingError` are handled by the text controls and are enabled when the start of the selection is in a misspelled word
  (selections of 256 characters or more, or with a line break, ignore errors).
- The default context menu of a control with spell checking shows, above Cut, Copy and Paste: the suggestions (bold), or the disabled item `(no spelling suggestions)`;
  a separator; `Ignore All`; a separator.
- `SpellCheck.SpellingReform`: `Prereform` and `Postreform` select the dictionary of that spelling, `PreAndPostreform` accepts a word that is correct in either.

## Deviations and limits

- The engine is Hunspell based, not the Windows service, so suggestions and some verdicts differ from WPF on Windows.
- TextBox squiggles use positioned runs for bidirectional and justified lines. Fedora 45 geometry tests cover a right-to-left paragraph, mixed-direction text, a right-to-left word and a wrapped justified line; broader text shaping and Windows comparison remain unverified.
- The squiggle is a red zig-zag of two device-independent units; WPF's exact pattern is not matched.
- The language of a `.lex` file is matched by primary language only.
- The `PHONE` algorithm is a port of the Aspell phonetic matcher as Hunspell uses it, compared line by line with the phonet.cxx of Hunspell but not against Hunspell output. Hunspell ranks phonetic candidates together with n-gram similarity scores; RPF ranks the words with an equal code after the edit-based stages and before the scan, and the n-gram words come last.
- The `BREAK` rules follow the manual: breaks are recursive, `^x` cuts `x` from the start and `x$` from the end, other patterns split at the first occurrence, and a word with ten or more places where a pattern starts is not broken. The limit of ten comes from the Hunspell sources as understood; it was not compared with Hunspell output.
- The compound and affix rules above are written from the description in the `hunspell(5)` manual and checked with its examples. Only the syllable rules and the compound word suggestions were compared with Hunspell output (the 1.7.2 binary, on the cases of the tests); dictionaries that depend on behaviour neither describes may be judged differently.
- The Windows and macOS spell checkers (below) are compiled and unit-tested against fakes on Linux; they have not run on Windows or macOS.

Verified on Linux. Not verified on Windows or macOS.

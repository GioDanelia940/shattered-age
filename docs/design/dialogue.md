# Dialogue

**Status:** how dialogue is shown was decided by the user on 2026-11-29. The notes on building it are Claude's proposals.

## How dialogue is shown (decided)

- **While developing:** no voice, and a speech bubble over the speaker's head.
- **In the finished game:** visual-novel style, like Tevi. Character portraits (illustrations) appear beside the text, with voice acting.
- **The same in both art styles.** Portraits and voices don't change when players switch to pixel art (D18).
- **The portraits' look:** semi-realistic anime illustrations, matching the concept sheets (`story/concept/`), with a set of expressions per character.

## Voice (decided 2026-11-29)

- **Japanese and English** voices. The player chooses the voice language.
- **Voiced as well as dialogue:**
  - the short remarks and muttering she makes while walking around;
  - her sounds in play, like hurt cries and the effort of a swing.
- **Some dialogue may stay unvoiced.** Which is still to decide.

## Building it (proposed)

- **Content and presentation stay separate.**
  - Each line carries who speaks, the text, the speaker's expression, and an ID.
  - The bubble uses only the speaker and the text. The portrait view also uses the expression. Voice files are found by the ID.
  - So replacing bubbles with portraits later changes only the view. Voice and translations slot in by ID, without touching the script.
- **Write expressions from the start,** even while only bubbles show, so the portrait version doesn't need a second pass over every line.
- **Yarn Spinner** fits this:
  - writers work in a script format made for dialogue;
  - every line gets an ID, for voice files and translations;
  - how lines are shown is a separate, swappable part.
- **The bubble:**
  - it's placed over the speaker's head the same way the interact prompt is, and follows them;
  - the Interact key (or Submit) moves to the next line;
  - it replaces today's greeting box (`DialogueBox`). NPCs already send their lines through `DialogueChannel`.

## Voice in the game (proposed)

- **Voice language and text language are separate settings,** so a player can hear Japanese and read English.
- **Sounds in play are sets, not lines.** Each language has a set per moment, such as hurt, light swing, heavy swing, dash, death and heal, with several takes each.
  - The game picks one at random and skips any that played recently, so they don't grate.
  - Gameplay events trigger them (taking a hit, an attack starting), never animation events (D16).
- **Remarks have IDs like any line,** and show as a bubble as well as being heard. They get cooldowns, so she doesn't repeat herself.
- **An idea for the team:** her voice could change with the porcelain. One recorded set, with an effect, a faint glassy ring, that grows with each stage. That's far cheaper than recording every stage.

## Open (for the team)

1. **The portrait tool:** GPT Image, like the concept sheets, or another. The test is whether one character's face stays the same across all her expressions.
2. **Which dialogue stays unvoiced,** if any.
3. **Short remarks:** should passing lines (an NPC muttering as she walks by) stay as bubbles in the finished game, with portraits only for real conversations?

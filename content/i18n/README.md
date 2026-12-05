# Translations

`strings.csv` holds every string the player reads in English, Japanese (`ja`) and Traditional Chinese
(`zh_Hant`). Run `dotnet run --project tools/strings` after changing any text, then fill both
languages; `tests/StringsTests` fails while a row is missing one. Use these words every time:
puzzles and locked choices only work when the same word comes back.

| English | Japanese | Traditional Chinese |
| --- | --- | --- |
| Aoi / Kenta | 葵 / 健太 | 葵 / 健太 |
| Kuroda, Mr. Kuroda (Old Mr. Kuroda) | 黒田, 黒田さん | 黑田, 黑田先生 (黑田老先生) |
| the Master / the shopkeeper | マスター / 店主 | 老闆 / 老闆娘 |
| Kissa Mori | 喫茶モリ | 森咖啡館 |
| Winter Gear (the shop, its sign says 冬物) | 「冬物」, 冬物の店 | 「冬物」, 冬物服飾店 |
| Knowledge / Guts / Fitness | 知識 / 度胸 / 体力 | 知識 / 膽量 / 體力 |
| Warmth / Bond | 体温 / 絆 | 體溫 / 羈絆 |
| notebook (the menu's) | 手帳 | 筆記 |
| the tablet's signs: GATE, COLD, SLEEP, FIRE, WAKE | 門, 寒さ, 眠り, 火, 目覚め | 門, 寒冷, 沉睡, 火, 喚醒 |
| the old rule | 古い掟 | 古老的規矩 |
| the shrine gate (torii) / hall / path | 鳥居 / 拝殿 / 参道 | 鳥居 / 拜殿 / 參道 |
| stone lantern | 石灯籠, 灯籠 | 石燈籠, 燈籠 |
| offering box | 賽銭箱 | 香油錢箱 |
| underpass / lane | ガード下 / 小道 | 地下道 / 小巷 |
| stove / firebox / dial / brass plate | ストーブ / 火室 / ダイヤル / 真鍮の板 | 暖爐 / 爐膛 / 轉盤 / 黃銅板 |
| shop bell | ベル | 鈴鐺 |
| charcoal / kindling / matchbox | 炭 / 焚きつけ / マッチ箱 | 木炭 / 引火物 / 火柴盒 |
| Aoi's notes / bike light / down coat | 葵のメモ / 自転車ライト / ダウンコート | 葵的筆記 / 腳踏車燈 / 羽絨外套 |

The tablet's rule is the stove's combination: "Only a fire wakes the sleeper" gives the dials FIRE,
WAKE, SLEEP, so every language keeps those words in that order.

- 門をくぐり、寒さの中で、ひとり眠る。火のみぞ目覚めさせる、眠れる者を。
- 穿過門，走進寒冷，一人沉睡。唯有火，能喚醒沉睡的人。

Rules:

- A notebook entry that quotes a line quotes its translation word for word.
- A Yarn line keeps its English speaker and ASCII colon ("Aoi: "). Narration has no ASCII colon
  and no `[ ] { } < >` (Yarn reads them as a speaker or markup); use 「」 for quotes and a
  full-width ： if one is needed.
- Same voice: second person, present tense, short sensory lines. Japanese narration in plain form
  without a pronoun; Chinese narration with 你, in standard written Traditional Chinese, no
  Cantonese. He says 妳 to Aoi and the shopkeeper.
- Amounts stay in yen: ¥7,800 in the interface, 七千八百円 / 七千八百日圓 when someone says it.
- Painted signs stay as painted; text written in the world (a sticker, a menu board, the brass plate)
  is translated.

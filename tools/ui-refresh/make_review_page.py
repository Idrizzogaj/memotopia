# Builds docs/ui-refresh-preview/ui-review.html (all renders embedded) from the PNGs in docs/ui-refresh-preview.
# Usage: python -I tools/ui-refresh/make_review_page.py   (run from the repo root; needs Pillow)
import base64, io, html
from PIL import Image
R = 'docs/ui-refresh-preview/'; S = R + 'scenes/'; V = 'docs/web/site-live-20261201/screens/v2/'
def enc(p):
    im = Image.open(p).convert('RGB'); im.thumbnail((440, 960)); b = io.BytesIO(); im.save(b, 'JPEG', quality=84)
    return 'data:image/jpeg;base64,' + base64.b64encode(b.getvalue()).decode()
G = [
 ('Start and menu', [('Home', S+'GameMenu.png', 'Same layout. Small grey texts now use Montserrat. NEW (small)'), ('Side menu', S+'side-menu-open.png', 'Unchanged.'), ('Account', S+'account-screen.png', 'Soft Save button and username field. NEW (small)'), ('Payment', S+'payment-screen.png', 'Unchanged.')]),
 ('Training and Challenge', [('Training hub', R+'hub-phone.png', 'NEW: icon tiles, rainbow Focus. Picture choices moved to Settings.'), ('Challenge: choose a game', R+'challenge-phone.png', 'NEW: pictures only, five games including Says.')]),
 ('Settings', [('New player, top', R+'settings-new-top.png', 'NEW. Locked choices are grey with a lock.'), ('New player, bottom', R+'settings-new-bottom.png', ''), ('Memory Athlete, top', R+'settings-athlete-top.png', 'Pictures and Words chosen.'), ('Memory Athlete, bottom', R+'settings-athlete-bottom.png', ''), ('The Deck, top', R+'settings-deck-top.png', 'Extra block: how the cards look.'), ('The Deck, bottom', R+'settings-deck-bottom.png', '')]),
 ('Memory games (original look, unchanged)', [('Levels', S+'LevelsScene.png', 'Original.'), ('Pairs', S+'PairsScene.png', 'Original. Pictures are the new simpler ones.'), ('Boxes', S+'BoxesScene.png', 'Original.'), ('Boxes, iPad', S+'Boxes-iPad.png', 'Original.'), ('Flash, memorise', S+'Flash-presentation.png', 'Original.'), ('Flash, recall', S+'FlashScene.png', 'Original.'), ('Result', S+'result-next-level.png', 'Original.')]),
 ('Tour: Home (new). Every tour shows once per account, the first time the screen opens, and again from Settings', [('Welcome', S+'tour-1.png', ''), ('Train', S+'tour-2.png', ''), ('Challenge', S+'tour-3.png', ''), ('Tips', S+'tour-4.png', ''), ('Videos', S+'tour-5.png', ''), ('Statistics', S+'tour-6.png', ''), ('Menu and Settings', S+'tour-7.png', ''), ('Ready', S+'tour-8.png', '')]),
 ('Tour: Training (new)', [('Intro', S+'tour-training-1.png', ''), ('Memory games', S+'tour-training-2.png', ''), ('Focus games', S+'tour-training-3.png', ''), ('Pictures, words, cards', S+'tour-training-4.png', ''), ('Go', S+'tour-training-5.png', '')]),
 ('Tour: Challenge (new)', [('Intro', S+'tour-challenge-1.png', ''), ('Choose a game', S+'tour-challenge-2.png', ''), ('Pick someone', S+'tour-challenge-3.png', ''), ('Play live', S+'tour-challenge-4.png', ''), ('Who wins', S+'tour-challenge-5.png', '')]),
 ('Tour: Statistics (new)', [('Progress', S+'tour-statistics-1.png', ''), ('Global score', S+'tour-statistics-2.png', ''), ('Achievements', S+'tour-statistics-3.png', ''), ('Your challenges', S+'tour-statistics-4.png', ''), ('Time and stars', S+'tour-statistics-5.png', '')]),
 ('Tour: Tips (new)', [('Intro', S+'tour-tips-1.png', ''), ('Free tips', S+'tour-tips-2.png', ''), ('Major System', S+'tour-tips-3.png', ''), ('Premium tips', S+'tour-tips-4.png', '')]),
 ('Tour: Videos (new; the video list is hidden behind the player in this render)', [('Intro', S+'tour-videos-1.png', ''), ('Start here', S+'tour-videos-2.png', ''), ('More lessons', S+'tour-videos-3.png', '')]),
 ('Tour: Settings (new)', [('Intro', S+'tour-settings-1.png', ''), ('Train with', S+'tour-settings-2.png', ''), ('Words, numbers, mix', S+'tour-settings-3.png', ''), ('Major System', S+'tour-settings-4.png', ''), ('More below', S+'tour-settings-5.png', '')]),
 ('Daily streak (new): the card at the bottom of Home and the Your day sheet', [('Home, new player', S+'streak-home-new.png', ''), ('Home, 6-day streak', S+'streak-home-six.png', ''), ('Your day, new player', S+'streak-sheet-new.png', ''), ('Your day, 6-day streak', S+'streak-sheet-six.png', 'Daily goal, rest days, coach tip and a Challenge a friend button')]),
 ('Try a game first (new): on the login page, no account needed', [('Login page button', S+'guest-login.png', 'The login form itself is drawn at runtime and is not in this render'), ('Ready', S+'guest-ready.png', ''), ('Playing', S+'guest-play.png', ''), ('After the round', S+'guest-result.png', '')]),
 ('Focus: Math', [('Before start', R+'focus-math-ready.png', 'NEW'), ('Playing', R+'focus-math-play.png', '')]),
 ('Focus: Boxes', [('Before start', R+'focus-boxes-ready.png', 'NEW'), ('Playing', R+'focus-boxes-play.png', '')]),
 ('Focus: Flash', [('Before start', R+'focus-flash-ready.png', 'NEW'), ('Playing', R+'focus-flash-play.png', '')]),
 ('Focus: Chain', [('Before start', R+'focus-chain-ready.png', 'NEW: the icon now shows squares, like the game'), ('Playing', R+'focus-chain-play.png', '')]),
 ('Other screens, my renders from earlier today (new look, before the last round)', [('Says', V+'says.jpg', ''), ('Arena', V+'arena.jpg', ''), ('The Deck', V+'deck.jpg', ''), ('Levels', V+'levels.jpg', '')]),
]
n = 0; out = []
for title, items in G:
    out.append('<section><h2>%s</h2><div class="row">' % html.escape(title))
    for cap, p, note in items:
        n += 1
        out.append('<figure><img src="%s" alt="%s"><figcaption><b>%d</b> %s%s</figcaption></figure>' % (enc(p), html.escape(cap), n, html.escape(cap), ('<span>' + html.escape(note) + '</span>') if note else ''))
    out.append('</div></section>')
head = '''<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Memotopia UI Review</title>
<style>
:root{--bg:#f7f5ff;--fg:#2b2b3a;--muted:#6f6f85;--accent:#7b1fff;--line:#e2dcf5}
body{background:var(--bg);color:var(--fg);font-family:Montserrat,Inter,system-ui,sans-serif;margin:0;padding:28px 16px 56px}
main{max-width:1200px;margin:0 auto}
h1{font-size:1.9rem;margin:0 0 .4rem}.lead{color:var(--muted);max-width:62ch;line-height:1.5;margin:0 0 1.2rem}
h2{font-size:1.15rem;margin:2.2rem 0 .8rem;padding-bottom:.4rem;border-bottom:1px solid var(--line)}
.row{display:flex;flex-wrap:wrap;gap:18px}
figure{margin:0;flex:0 1 260px;min-width:0}
figure img{width:100%;height:auto;display:block;border-radius:20px;border:1px solid var(--line);background:#fff}
figcaption{padding:.55rem .2rem 0;font-size:.85rem;line-height:1.35}
figcaption b{display:inline-block;min-width:1.7rem;text-align:center;background:var(--accent);color:#fff;border-radius:999px;margin-right:.4rem;padding:.05rem .2rem}
figcaption span{display:block;color:var(--muted);margin-top:.15rem}
</style></head><body><main>
<h1>Memotopia UI review</h1>
<p class="lead">Every screen I can render before a build, as phone screenshots. Reply with the numbers that are OK and the numbers to change. NEW marks what is redesigned; the rest is the original look.</p>
'''
foot = '<h2>Not in this list</h2><p class="lead">Challenge lobby, the live-challenge pulse, Global top 100, statistics, tips, videos and the Says game need server data or a running game, so I show them after the first test on the phone.</p></main></body></html>'
open(R + 'ui-review.html', 'w', encoding='utf-8').write(head + '\n'.join(out) + foot)
print(n, 'pictures')

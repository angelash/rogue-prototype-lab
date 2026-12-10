# 奶家乱炖

[双击打开 `index.html`](index.html) 就能玩，页面、插画和音效都在一个文件里。

先把柚子拖到表情贴上，也可以依次点选它们。发现的新物件会加入材料架，可以取出来继续合成。同一种材料可点两次。右上角的图鉴会记下试成功的配方，完成奶家合照后可以存一张 PNG。

v0.1 有 25 个物件、27 条配方、3 个目标。采用单人自由探索和浏览器本地进度。

- [玩法与配方设计](../../docs/design/nailong-alchemy/README.md)
- [开发要求与验收记录](DEVELOPMENT.md)
- [插画原图](art/ingredient-sheet-7c91bd.png) · [生成提示词](art/ingredient-sheet-prompt-4b530e.txt)

## 复验

本机装有 Edge、Python、Playwright 和 Pillow 时，在仓库根目录运行。

```powershell
python -X utf8 prototypes/proto-nailong-alchemy/tests/playtest.py --evidence .local/nailong-alchemy-qa
```

更换或调整图集后，用 Pillow 重新打包嵌入 `index.html`。

```powershell
python -X utf8 prototypes/proto-nailong-alchemy/art/pack_sprites.py
```

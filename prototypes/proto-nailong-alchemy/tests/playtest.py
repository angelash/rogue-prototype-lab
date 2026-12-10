"""Exercise the shipped file in Edge through mouse, keyboard and touch input."""

import argparse
from functools import partial
import json
from pathlib import Path
import re

from PIL import Image
from playwright.sync_api import expect, sync_playwright


FILE = Path(__file__).resolve().parents[1] / "index.html"
SAVE_KEY = "nailong-alchemy.progress.v1"


def check_content():
    data = json.loads(re.search(r'id="alchemy-data"[^>]*>(.*?)</script>', FILE.read_text(encoding="utf-8"), re.S)[1])
    names = {code: name for code, name, _ in data["items"]}
    assert len(names) == len(data["items"]) == 25
    starters = set(data["starters"])
    keys = set()
    reachable = set(starters)
    for left, right, result in data["recipes"]:
        key = tuple(sorted((left, right)))
        assert key not in keys
        assert left in reachable and right in reachable and result in names
        keys.add(key)
        reachable.add(result)
    assert len(keys) == 27 and reachable == names.keys()
    assert all(goal in reachable - starters for goal, _ in data["goals"])
    return data, names


def center(locator):
    box = locator.bounding_box()
    return box["x"] + box["width"] / 2, box["y"] + box["height"] / 2


def drag(page, origin, x, y):
    page.mouse.move(*center(origin))
    page.mouse.down()
    page.mouse.move(x, y, steps=12)
    page.mouse.up()


def tile(page, item):
    return page.locator(f'.shelf-tile[data-item="{item}"]')


def token(page, item):
    return page.locator(f'.token[data-item="{item}"]')


def combine(page, left, right, result, method="click"):
    getattr(tile(page, left), method)()
    getattr(tile(page, right), method)()
    expect(token(page, result).last).to_be_visible()
    expect(tile(page, result)).to_be_visible()


def screenshot(target, page, filename):
    if target:
        page.screenshot(path=target / filename, animations="disabled")


def new_page(context, problems):
    page = context.new_page()
    page.on("pageerror", lambda error: problems.append(str(error)))
    page.on("request", lambda request: problems.append(request.url) if request.url.startswith(("http://", "https://")) else None)
    page.goto(FILE.as_uri())
    return page


def desktop(browser, data, names, evidence):
    problems = []
    context = browser.new_context(offline=True, accept_downloads=True, viewport={"width": 1440, "height": 900})
    page = new_page(context, problems)
    shelf_pair = partial(combine, page)
    count = page.locator("#catalog-count")
    reaction = page.locator("#reaction-title")
    expect(count).to_have_text("5 / 25")
    screenshot(evidence, page, "desktop-start.png")
    mirror = new_page(context, problems)
    page.bring_to_front()

    drag(page, token(page, "pomelo"), *center(token(page, "face")))
    expect(reaction).to_have_text("发现了奶柚")
    expect(count).to_have_text("6 / 25")
    expect(mirror.locator("#catalog-count")).to_have_text("6 / 25")

    page.locator("#hint-toggle").click()
    expect(page.locator("#hint-copy")).to_have_text("下一步试试柚子和雨靴。")
    page.locator("#lay-hint").click()
    drag(page, token(page, "boot"), *center(token(page, "pomelo")))
    expect(reaction).to_have_text("发现了防雨柚")
    expect(page.locator("#hint-copy")).to_contain_text("小鱼和雨靴")
    page.locator("#hint-toggle").click()

    tile(page, "egg").click()
    tile(page, "fish").click()
    expect(reaction).to_have_text("这俩没反应")
    expect(token(page, "egg")).to_be_visible()
    expect(token(page, "fish")).to_be_visible()
    expect(count).to_have_text("7 / 25")

    page.locator("#clear").click()
    expect(page.locator(".token")).to_have_count(0)
    stage = page.locator("#stage").bounding_box()
    drop_x, drop_y = stage["x"] + stage["width"] * .41, stage["y"] + stage["height"] * .4
    drag(page, tile(page, "boot"), drop_x, drop_y)
    positioned = center(token(page, "boot"))
    assert abs(positioned[0] - drop_x) < 4 and abs(positioned[1] - drop_y) < 4
    drag(page, token(page, "boot"), 15, 100)
    assert center(token(page, "boot")) == positioned
    drag(page, tile(page, "fish"), *positioned)
    expect(reaction).to_have_text("发现了靴中鱼")

    # A fresh input can immediately follow a successful pointer drop.
    tile(page, "face").press("Enter")
    expect(tile(page, "face")).to_have_attribute("aria-pressed", "true")
    tile(page, "egg").press("Enter")
    expect(reaction).to_have_text("发现了奶蛋")
    tile(page, "pomelo").press("Enter")
    page.keyboard.press("Escape")
    expect(tile(page, "pomelo")).to_have_attribute("aria-pressed", "false")
    tile(page, "fish").click()
    expect(tile(page, "fish")).to_have_attribute("aria-pressed", "true")
    tile(page, "fish").click()
    expect(reaction).to_have_text("发现了鱼籽")
    screenshot(evidence, page, "desktop-discovery.png")

    for left, right, result in data["recipes"]:
        shelf_pair(left, right, result)
        expect(reaction).to_contain_text(names[result])
    expect(count).to_have_text("25 / 25")
    expect(page.locator("#goal-title")).to_have_text("奶家到齐了")
    expect(mirror.locator("#catalog-count")).to_have_text("25 / 25")
    saved = page.evaluate("key => JSON.parse(localStorage.getItem(key))", SAVE_KEY)
    assert len(saved["records"]) == len(set(saved["records"])) == 27
    shelf_pair("face", "pomelo", "milk-pomelo")
    expect(reaction).to_have_text("又做出一个奶柚")
    assert page.evaluate("key => JSON.parse(localStorage.getItem(key)).records.length", SAVE_KEY) == 27

    page.locator("#open-catalog").click()
    expect(page.locator("#catalog")).to_be_visible()
    page.locator("#catalog-search").fill("防雨柚")
    expect(page.locator(".catalog-cell")).to_have_count(1)
    page.locator(".catalog-cell").click()
    expect(page.locator("#catalog-detail li")).to_have_count(2)
    expect(page.locator("#catalog-detail")).to_contain_text("奶柚 ＋ 雨衣")
    expect(page.locator("#catalog-detail")).to_contain_text("柚子 ＋ 雨靴")
    page.locator("#catalog-search").fill("没有这个名字")
    expect(page.locator("#empty-search")).to_be_visible()
    page.locator("#catalog-search").fill("")
    screenshot(evidence, page, "catalog.png")
    page.keyboard.press("Escape")
    expect(page.locator("#catalog")).to_be_hidden()

    with page.expect_download() as downloaded:
        page.locator("#save-photo").click()
    receipt = downloaded.value
    assert receipt.suggested_filename == "奶家合照.png"
    with Image.open(receipt.path()) as photo:
        assert photo.format == "PNG" and photo.size == (1024, 768)
        assert photo.getpixel((512, 410))[:3] != (249, 239, 214)
    if evidence:
        receipt.save_as(evidence / "family-photo.png")

    page.locator("#sound").click()
    expect(page.locator("#sound")).to_have_text("声音关")
    page.reload()
    expect(count).to_have_text("25 / 25")
    expect(page.locator("#sound")).to_have_text("声音关")
    expect(page.locator("#reaction-title")).to_have_text("接着炖")
    assert not problems, problems
    context.close()
    print("桌面浏览器离线通过 27 条配方、25 个物件、同种合成、失败、拖放、键盘、图鉴、PNG、静音恢复和同源标签页同步")


def mobile(browser, evidence):
    problems = []
    context = browser.new_context(offline=True, device_scale_factor=1, has_touch=True, is_mobile=True)
    page = new_page(context, problems)
    for width, height in [(320, 730), (390, 844), (768, 900)]:
        page.set_viewport_size({"width": width, "height": height})
        assert page.evaluate("document.documentElement.scrollWidth") == width
    page.set_viewport_size({"width": 390, "height": 844})
    screenshot(evidence, page, "mobile-start.png")
    token(page, "pomelo").tap()
    token(page, "face").tap()
    expect(page.locator("#reaction-title")).to_have_text("发现了奶柚")
    combine(page, "boot", "boot", "coat", method="tap")
    combine(page, "milk-pomelo", "coat", "rain-pomelo", method="tap")
    combine(page, "fish", "boot", "boot-fish", method="tap")
    combine(page, "boot-fish", "rain-pomelo", "rain-team", method="tap")
    expect(page.locator("#goal-title")).to_have_text("拍一张奶家合照")
    page.reload()
    expect(tile(page, "rain-team")).to_be_visible()
    page.locator("#open-catalog").tap()
    expect(page.locator("#catalog-progress")).to_have_text("已记录 10 / 25 个物件")
    page.locator("#close-catalog").tap()
    expect(page.locator("#catalog")).to_be_hidden()
    page.evaluate("key => localStorage.setItem(key, '{broken')", SAVE_KEY)
    page.reload()
    expect(page.locator("#storage-note")).to_be_visible()
    expect(page.locator("#catalog-count")).to_have_text("5 / 25")
    combine(page, "face", "egg", "milk-egg", method="tap")
    expect(page.locator("#storage-note")).to_be_hidden()
    assert not problems, problems
    context.close()
    print("移动尺寸与触摸模拟通过 320/390/768 px 布局、触摸配方、雨天小队、刷新恢复、损坏存档回退")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--evidence", type=Path)
    args = parser.parse_args()
    if args.evidence:
        args.evidence.mkdir(parents=True, exist_ok=True)
    content, names_by_id = check_content()
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch(channel="msedge", headless=True)
        desktop(browser, content, names_by_id, args.evidence)
        mobile(browser, args.evidence)
        browser.close()

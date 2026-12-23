#!/usr/bin/env python3
import pathlib
import re
import subprocess
import sys

COMPAT = r'''
#include <algorithm>
#include <cstdint>
#include <cstring>
#include <type_traits>
#include <vector>

namespace flexcompat {
template <class To, class From>
inline To bit_cast(const From& from) noexcept {
  static_assert(sizeof(To) == sizeof(From), "size mismatch");
  To to;
  std::memcpy(&to, &from, sizeof(To));
  return to;
}
template <class T>
constexpr int bit_width(T value) noexcept {
  int bits = 0;
  auto v = static_cast<std::make_unsigned_t<T>>(value);
  while (v != 0) {
    ++bits;
    v = static_cast<std::make_unsigned_t<T>>(v >> 1);
  }
  return bits;
}
template <class T>
class span {
 public:
  using iterator = T*;
  span() = default;
  span(T* data, std::size_t size) : data_(data), size_(size) {}
  template <class U>
  span(const std::vector<U>& v) : data_(v.data()), size_(v.size()) {}
  iterator begin() const { return data_; }
  iterator end() const { return data_ + size_; }
  std::size_t size() const { return size_; }
  bool empty() const { return size_ == 0; }
  T& operator[](std::size_t i) const { return data_[i]; }

 private:
  T* data_ = nullptr;
  std::size_t size_ = 0;
};
}
'''


def once(text, old, new, name):
    if old not in text:
        sys.exit(f"{name}: expected text not found, update the patch: {old[:70]!r}")
    return text.replace(old, new)


def default_equality(text, name):
    pattern = re.compile(r"bool operator==\(const (\w+)& other\) const = default;")
    while True:
        m = pattern.search(text)
        if not m:
            return text
        struct = m.group(1)
        start = [s for s in re.finditer(r"struct " + struct + r" \{", text) if s.end() < m.start()][-1].end()
        body = re.sub(r"//.*", "", text[start:m.start()])
        body = re.sub(r"\{\}", "", body)
        depth, flat = 0, []
        for ch in body:
            if ch == "{":
                depth += 1
            elif ch == "}":
                depth -= 1
                if depth == 0:
                    flat.append(";")
            elif depth == 0:
                flat.append(ch)
        fields = []
        for stmt in "".join(flat).split(";"):
            stmt = " ".join(stmt.split())
            if not stmt or "(" in stmt:
                continue
            fields.append(re.sub(r"\s*=.*", "", stmt).split()[-1])
        if not fields:
            sys.exit(f"{name}: no fields found in {struct}")
        compare = " && ".join(f"{f} == other.{f}" for f in fields)
        text = text[:m.start()] + (
            f"bool operator==(const {struct}& other) const {{ return {compare}; }}\n"
            f"  bool operator!=(const {struct}& other) const {{ return !(*this == other); }}") + text[m.end():]


def to_cpp17(text, name):
    if name.endswith("enums/YogaEnums.h"):
        text = once(text, "template <typename EnumT>\nconcept Enumeration = std::is_enum_v<EnumT>;", "", name)
        text = once(text, "template <typename EnumT>\nconcept HasOrdinality = (ordinalCount<EnumT>() > 0);", "", name)
        text = once(text, "constexpr auto to_underlying(Enumeration auto e) noexcept {",
                    "template <typename EnumT>\nconstexpr auto to_underlying(EnumT e) noexcept {", name)
        text = once(text, "bool operator==(const Iterator& other) const = default;",
                    "bool operator==(const Iterator& other) const { return e == other.e; }\n"
                    "    bool operator!=(const Iterator& other) const { return e != other.e; }", name)
    text = re.sub(r"template <(Enumeration|HasOrdinality) ", "template <typename ", text)
    if name.endswith("numeric/Comparison.h"):
        text = re.sub(r"constexpr bool (isUndefined|isDefined)\(std::floating_point auto value\)",
                      r"template <typename F>\nconstexpr bool \1(F value)", text)
        text = once(text, "constexpr bool isinf(auto value)", "template <typename F>\nconstexpr bool isinf(F value)", name)
        text = re.sub(r"constexpr auto (\w+)\(\s*std::floating_point auto a,\s*std::floating_point auto b\)",
                      r"template <typename F, typename G>\nconstexpr auto \1(F a, G b)", text)
    if name.endswith("algorithm/OrderedChildren.h"):
        text = once(text, "std::ranges::is_sorted(children_, {}, order)",
                    "std::is_sorted(children_.begin(), children_.end(), [&](const yoga::Node* a, const yoga::Node* b) "
                    "{ return order(a) < order(b); })", name)
        text = once(text, "std::ranges::stable_sort(copy_, {}, order)",
                    "std::stable_sort(copy_.begin(), copy_.end(), [&](const yoga::Node* a, const yoga::Node* b) "
                    "{ return order(a) < order(b); })", name)
    if name.endswith("node/LayoutableChildren.h"):
        text = once(text, "static_assert(std::input_iterator<LayoutableChildren<T>::Iterator>);", "", name)
    if name.endswith("event/event.cpp"):
        text = re.sub(r"\bNode\b", "SubscriberNode", text)
    if name.endswith("numeric/FloatOptional.h"):
        for a, b in (("FloatOptional", "FloatOptional"), ("FloatOptional", "float"), ("float", "FloatOptional")):
            head = f"constexpr bool operator==({a} lhs, {b} rhs) {{"
            text = once(text, head, f"constexpr bool operator==({a} lhs, {b} rhs);\n"
                        f"constexpr bool operator!=({a} lhs, {b} rhs) {{\n  return !(lhs == rhs);\n}}\n" + head, name)
    for style in ("StyleLength", "StyleSizeLength"):
        head = f"constexpr bool operator==(const {style}& rhs) const {{"
        if name.endswith(f"style/{style}.h"):
            text = once(text, head, f"constexpr bool operator!=(const {style}& rhs) const {{ return !(*this == rhs); }}\n  " + head, name)
    if name.endswith("style/Style.h"):
        head = "bool operator==(const Style& other) const {"
        text = once(text, head, "bool operator!=(const Style& other) const { return !(*this == other); }\n  " + head, name)
    if name.endswith("YGMacros.h"):
        text = re.sub(r"#define YG_EXPORT .+", "#define YG_EXPORT", text)
    text = default_equality(text, name)
    text = text.replace("constinit ", "").replace("std::bit_cast", "flexcompat::bit_cast")
    text = text.replace("std::bit_width", "flexcompat::bit_width").replace("std::span", "flexcompat::span")
    text = re.sub(r"\s*\[\[(un)?likely\]\]", "", text)
    return re.sub(r"#include <(bit|concepts|span|ranges|compare)>\n", "", text)


def rename(text):
    text = re.sub(r"\bYG", "FXYG", text)
    text = re.sub(r"\bfacebook::yoga\b", "flexel::yoga", text)
    return re.sub(r"\bnamespace facebook\b", "namespace flexel", text)


def main():
    if len(sys.argv) != 3:
        sys.exit("usage: amalgamate.py <yoga checkout> <output .cpp>")
    yoga, out = pathlib.Path(sys.argv[1]).resolve(), pathlib.Path(sys.argv[2])
    here = pathlib.Path(__file__).resolve().parent
    seen = set()

    def inline(path, name):
        lines = []
        for line in to_cpp17(path.read_text(), name).splitlines():
            m = re.match(r'\s*#\s*include\s*[<"]([^>"]+)[>"]', line)
            if m:
                inc = m.group(1)
                target = yoga / inc if inc.startswith("yoga/") else path.parent / inc
                if target.is_file():
                    key = target.resolve()
                    if key not in seen:
                        seen.add(key)
                        lines += inline(target, str(target.relative_to(yoga)))
                    continue
            if line.strip() == "#pragma once":
                continue
            lines.append(line)
        return lines

    commit = subprocess.run(["git", "-C", str(yoga), "rev-parse", "HEAD"], capture_output=True, text=True).stdout.strip()
    body = []
    for cpp in sorted((yoga / "yoga").rglob("*.cpp")):
        body += inline(cpp, str(cpp.relative_to(yoga)))
    bridge = (here / "src" / "flex_bridge.cpp").read_text()
    text = (
        f"// Generated by Native~/amalgamate.py from Yoga {commit}. Do not edit.\n"
        "// Yoga: Copyright (c) Meta Platforms, Inc. and affiliates. MIT license, see Third Party Notices.md.\n"
        "#if defined(__clang__)\n#pragma clang diagnostic ignored \"-Wc++20-designator\"\n#pragma clang diagnostic ignored \"-Wc++20-extensions\"\n#endif\n"
        + rename(COMPAT + "\n".join(body)) + "\n" + bridge)
    out.write_text(text)


main()

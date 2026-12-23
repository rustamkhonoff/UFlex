#include <cassert>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstdlib>

struct Length { float value; int32_t unit; };
struct Style {
  int32_t display = 0, positionType = 1, direction = 0, flexDirection = 0, flexWrap = 0, overflow = 0, boxSizing = 0,
          justifyContent = 0, alignItems = 4, alignSelf = 0, alignContent = 0, order = 0;
  float flexGrow = 0, flexShrink = 0, aspectRatio = 0;
  Length flexBasis{0, 3}, width{0, 3}, height{0, 3}, minWidth{}, minHeight{}, maxWidth{}, maxHeight{};
  Length margin[4]{}, padding[4]{}, inset[4]{};
  float border[4]{};
  Length columnGap{}, rowGap{};
};
struct Rect { int32_t node; float x, y, width, height; };
using Measure = void (*)(int32_t, int32_t, float, int32_t, float, int32_t, float*);
extern "C" {
int32_t flx_style_size();
void* flx_tree_create(int32_t, Measure);
void flx_tree_destroy(void*);
void flx_tree_config(void*, float, int32_t);
int32_t flx_node_create(void*);
void flx_node_destroy(void*, int32_t);
void flx_node_set_children(void*, int32_t, const int32_t*, int32_t);
void flx_node_set_measured(void*, int32_t, int32_t, int32_t);
void flx_set_styles(void*, const int32_t*, const Style*, int32_t);
void flx_mark_dirty(void*, const int32_t*, int32_t);
int32_t flx_calculate(void*, int32_t, float, float, int32_t, Rect*, int32_t);
}

#define CHECK(c) do { if (!(c)) { printf("FAILED line %d: %s\n", __LINE__, #c); exit(1); } } while (0)

static int measures = 0;
static float lineHeight = 20;
static void measure(int32_t tree, int32_t, float width, int32_t mode, float, int32_t, float* out) {
  CHECK(tree == 7);
  measures++;
  const float full = 180, w = mode == 0 ? full : std::fmin(width, full);
  out[0] = w;
  out[1] = lineHeight * std::ceil(full / w);
}

int main() {
  CHECK(flx_style_size() == sizeof(Style));
  void* t = flx_tree_create(7, measure);
  flx_tree_config(t, 1, 0);
  int32_t root = flx_node_create(t), icon = flx_node_create(t), text = flx_node_create(t);
  int32_t kids[2] = {icon, text};
  flx_node_set_children(t, root, kids, 2);
  flx_node_set_measured(t, text, 1, 1);
  Style s[3];
  s[0].flexDirection = 2;
  s[0].columnGap = {10, 1};
  for (auto& p : s[0].padding) p = {5, 1};
  s[1].width = {30, 1};
  s[1].height = {30, 1};
  s[2].flexGrow = s[2].flexShrink = 1;
  int32_t ids[3] = {root, icon, text};
  flx_set_styles(t, ids, s, 3);
  Rect r[8];

  CHECK(flx_calculate(t, root, 300, NAN, 1, r, 8) == 3);
  CHECK(r[0].node == root && r[0].width == 300 && r[0].height == 40);
  CHECK(r[2].node == text && r[2].x == 45 && r[2].width == 250);
  measures = 0;
  CHECK(flx_calculate(t, root, 300, NAN, 1, r, 8) == 0 && measures == 0);
  CHECK(flx_calculate(t, root, 150, NAN, 1, r, 8) == 2);
  CHECK(r[0].height == 50 && r[1].node == text && r[1].width == 100 && r[1].height == 40);
  lineHeight = 30;
  flx_mark_dirty(t, &text, 1);
  CHECK(flx_calculate(t, root, 150, NAN, 1, r, 8) == 2 && r[0].height == 70);
  int32_t swapped[2] = {text, icon};
  flx_node_set_children(t, root, swapped, 2);
  CHECK(flx_calculate(t, root, 150, NAN, 1, r, 8) == 2 && r[0].node == text && r[0].x == 5);
  flx_node_destroy(t, icon);
  CHECK(flx_calculate(t, root, 150, NAN, 1, r, 8) >= 1);
  CHECK(flx_node_create(t) == icon);
  flx_tree_destroy(t);
  printf("bridge test passed\n");
}

#if defined(_WIN32)
#define FLEX_API extern "C" __declspec(dllexport)
#else
#define FLEX_API extern "C" __attribute__((visibility("default")))
#endif

namespace {

struct FlexLength {
  float value;
  int32_t unit;
};

struct FlexStyle {
  int32_t display;
  int32_t positionType;
  int32_t direction;
  int32_t flexDirection;
  int32_t flexWrap;
  int32_t overflow;
  int32_t boxSizing;
  int32_t justifyContent;
  int32_t alignItems;
  int32_t alignSelf;
  int32_t alignContent;
  int32_t order;
  float flexGrow;
  float flexShrink;
  float aspectRatio;
  FlexLength flexBasis;
  FlexLength width, height, minWidth, minHeight, maxWidth, maxHeight;
  FlexLength margin[4];
  FlexLength padding[4];
  FlexLength inset[4];
  float border[4];
  FlexLength columnGap, rowGap;
};

struct FlexRect {
  int32_t node;
  float x, y, width, height;
};

using MeasureCallback = void (*)(
    int32_t tree,
    int32_t node,
    float width,
    int32_t widthMode,
    float height,
    int32_t heightMode,
    float* outSize);

struct Tree;

struct Slot {
  Tree* tree = nullptr;
  int32_t id = 0;
  FXYGNodeRef node = nullptr;
  FlexRect last{-1, 0, 0, 0, 0};
};

struct Tree {
  int32_t id = 0;
  MeasureCallback measure = nullptr;
  FXYGConfigRef config = nullptr;
  std::vector<std::unique_ptr<Slot>> slots;
  std::vector<int32_t> freeIds;
  std::vector<FXYGNodeRef> scratch;
};

Slot* slotOf(FXYGNodeConstRef node) {
  return static_cast<Slot*>(FXYGNodeGetContext(node));
}

FXYGSize measureNode(
    FXYGNodeConstRef node,
    float width,
    FXYGMeasureMode widthMode,
    float height,
    FXYGMeasureMode heightMode) {
  Slot* slot = slotOf(node);
  float size[2] = {0, 0};
  slot->tree->measure(
      slot->tree->id, slot->id, width, widthMode, height, heightMode, size);
  return FXYGSize{size[0], size[1]};
}

#define FLEX_SET_SIZE(NAME, LEN)                                      \
  switch (static_cast<FXYGUnit>((LEN).unit)) {                        \
    case FXYGUnitPoint: FXYGNodeStyleSet##NAME(n, (LEN).value); break; \
    case FXYGUnitPercent:                                             \
      FXYGNodeStyleSet##NAME##Percent(n, (LEN).value);                \
      break;                                                          \
    case FXYGUnitMaxContent: FXYGNodeStyleSet##NAME##MaxContent(n); break; \
    case FXYGUnitFitContent: FXYGNodeStyleSet##NAME##FitContent(n); break; \
    case FXYGUnitStretch: FXYGNodeStyleSet##NAME##Stretch(n); break;  \
    default: FLEX_SET_DEFAULT(NAME); break;                           \
  }

void applyStyle(FXYGNodeRef n, const FlexStyle& s) {
  FXYGNodeStyleSetDisplay(n, static_cast<FXYGDisplay>(s.display));
  FXYGNodeStyleSetPositionType(n, static_cast<FXYGPositionType>(s.positionType));
  FXYGNodeStyleSetDirection(n, static_cast<FXYGDirection>(s.direction));
  FXYGNodeStyleSetFlexDirection(n, static_cast<FXYGFlexDirection>(s.flexDirection));
  FXYGNodeStyleSetFlexWrap(n, static_cast<FXYGWrap>(s.flexWrap));
  FXYGNodeStyleSetOverflow(n, static_cast<FXYGOverflow>(s.overflow));
  FXYGNodeStyleSetBoxSizing(n, static_cast<FXYGBoxSizing>(s.boxSizing));
  FXYGNodeStyleSetJustifyContent(n, static_cast<FXYGJustify>(s.justifyContent));
  FXYGNodeStyleSetAlignItems(n, static_cast<FXYGAlign>(s.alignItems));
  FXYGNodeStyleSetAlignSelf(n, static_cast<FXYGAlign>(s.alignSelf));
  FXYGNodeStyleSetAlignContent(n, static_cast<FXYGAlign>(s.alignContent));
  FXYGNodeStyleSetOrder(n, s.order);
  FXYGNodeStyleSetFlexGrow(n, s.flexGrow);
  FXYGNodeStyleSetFlexShrink(n, s.flexShrink);
  FXYGNodeStyleSetAspectRatio(n, s.aspectRatio > 0 ? s.aspectRatio : FXYGUndefined);

#define FLEX_SET_DEFAULT(NAME) FXYGNodeStyleSet##NAME##Auto(n)
  FLEX_SET_SIZE(FlexBasis, s.flexBasis)
  FLEX_SET_SIZE(Width, s.width)
  FLEX_SET_SIZE(Height, s.height)
#undef FLEX_SET_DEFAULT
#define FLEX_SET_DEFAULT(NAME) FXYGNodeStyleSet##NAME(n, FXYGUndefined)
  FLEX_SET_SIZE(MinWidth, s.minWidth)
  FLEX_SET_SIZE(MinHeight, s.minHeight)
  FLEX_SET_SIZE(MaxWidth, s.maxWidth)
  FLEX_SET_SIZE(MaxHeight, s.maxHeight)
#undef FLEX_SET_DEFAULT

  const FXYGEdge edges[4] = {FXYGEdgeLeft, FXYGEdgeTop, FXYGEdgeRight, FXYGEdgeBottom};
  for (int i = 0; i < 4; i++) {
    const FXYGEdge e = edges[i];
    const FlexLength m = s.margin[i], p = s.padding[i], o = s.inset[i];
    if (m.unit == FXYGUnitAuto) {
      FXYGNodeStyleSetMarginAuto(n, e);
    } else if (m.unit == FXYGUnitPercent) {
      FXYGNodeStyleSetMarginPercent(n, e, m.value);
    } else {
      FXYGNodeStyleSetMargin(n, e, m.unit == FXYGUnitPoint ? m.value : FXYGUndefined);
    }
    if (p.unit == FXYGUnitPercent) {
      FXYGNodeStyleSetPaddingPercent(n, e, p.value);
    } else {
      FXYGNodeStyleSetPadding(n, e, p.unit == FXYGUnitPoint ? p.value : FXYGUndefined);
    }
    if (o.unit == FXYGUnitAuto) {
      FXYGNodeStyleSetPositionAuto(n, e);
    } else if (o.unit == FXYGUnitPercent) {
      FXYGNodeStyleSetPositionPercent(n, e, o.value);
    } else {
      FXYGNodeStyleSetPosition(n, e, o.unit == FXYGUnitPoint ? o.value : FXYGUndefined);
    }
    FXYGNodeStyleSetBorder(n, e, s.border[i]);
  }
  const FXYGGutter gutters[2] = {FXYGGutterColumn, FXYGGutterRow};
  const FlexLength gaps[2] = {s.columnGap, s.rowGap};
  for (int i = 0; i < 2; i++) {
    if (gaps[i].unit == FXYGUnitPercent) {
      FXYGNodeStyleSetGapPercent(n, gutters[i], gaps[i].value);
    } else {
      FXYGNodeStyleSetGap(n, gutters[i], gaps[i].unit == FXYGUnitPoint ? gaps[i].value : FXYGUndefined);
    }
  }
}

void emit(Slot* slot, FlexRect r, FlexRect* out, int32_t capacity, int32_t& count) {
  FlexRect& l = slot->last;
  if (l.node == r.node && l.x == r.x && l.y == r.y && l.width == r.width && l.height == r.height) {
    return;
  }
  if (count < capacity) {
    out[count++] = r;
    l = r;
  }
}

void collect(FXYGNodeRef node, float parentWidth, float parentHeight, FlexRect* out, int32_t capacity, int32_t& count) {
  const bool contents = FXYGNodeStyleGetDisplay(node) == FXYGDisplayContents;
  if (!contents && !FXYGNodeGetHasNewLayout(node)) {
    return;
  }
  FXYGNodeSetHasNewLayout(node, false);
  Slot* slot = slotOf(node);
  FlexRect r{slot->id, 0, 0, parentWidth, parentHeight};
  if (!contents) {
    r = FlexRect{
        slot->id,
        FXYGNodeLayoutGetLeft(node),
        FXYGNodeLayoutGetTop(node),
        FXYGNodeLayoutGetWidth(node),
        FXYGNodeLayoutGetHeight(node)};
  }
  emit(slot, r, out, capacity, count);
  const size_t n = FXYGNodeGetChildCount(node);
  for (size_t i = 0; i < n; i++) {
    collect(FXYGNodeGetChild(node, i), r.width, r.height, out, capacity, count);
  }
}

}

FLEX_API int32_t flx_style_size() {
  return static_cast<int32_t>(sizeof(FlexStyle));
}

FLEX_API void* flx_tree_create(int32_t id, MeasureCallback measure) {
  Tree* t = new Tree();
  t->id = id;
  t->measure = measure;
  t->config = FXYGConfigNew();
  return t;
}

FLEX_API void flx_tree_destroy(Tree* t) {
  for (auto& s : t->slots) {
    if (s && s->node != nullptr) {
      FXYGNodeRemoveAllChildren(s->node);
    }
  }
  for (auto& s : t->slots) {
    if (s && s->node != nullptr) {
      FXYGNodeFree(s->node);
    }
  }
  FXYGConfigFree(t->config);
  delete t;
}

FLEX_API void flx_tree_config(Tree* t, float pointScaleFactor, int32_t errata) {
  FXYGConfigSetPointScaleFactor(t->config, pointScaleFactor);
  FXYGConfigSetErrata(t->config, static_cast<FXYGErrata>(errata));
}

FLEX_API int32_t flx_node_create(Tree* t) {
  int32_t id;
  if (!t->freeIds.empty()) {
    id = t->freeIds.back();
    t->freeIds.pop_back();
  } else {
    id = static_cast<int32_t>(t->slots.size());
    t->slots.push_back(std::make_unique<Slot>());
  }
  Slot* s = t->slots[id].get();
  s->tree = t;
  s->id = id;
  s->last = FlexRect{-1, 0, 0, 0, 0};
  s->node = FXYGNodeNewWithConfig(t->config);
  FXYGNodeSetContext(s->node, s);
  return id;
}

FLEX_API void flx_node_destroy(Tree* t, int32_t id) {
  Slot* s = t->slots[id].get();
  FXYGNodeRef owner = FXYGNodeGetOwner(s->node);
  if (owner != nullptr) {
    FXYGNodeRemoveChild(owner, s->node);
  }
  FXYGNodeRemoveAllChildren(s->node);
  FXYGNodeFree(s->node);
  s->node = nullptr;
  t->freeIds.push_back(id);
}

FLEX_API void flx_node_set_children(Tree* t, int32_t id, const int32_t* children, int32_t count) {
  FXYGNodeRef node = t->slots[id]->node;
  const size_t current = FXYGNodeGetChildCount(node);
  bool same = current == static_cast<size_t>(count);
  for (int32_t i = 0; same && i < count; i++) {
    same = FXYGNodeGetChild(node, i) == t->slots[children[i]]->node;
  }
  if (same) {
    return;
  }
  t->scratch.clear();
  for (int32_t i = 0; i < count; i++) {
    FXYGNodeRef child = t->slots[children[i]]->node;
    FXYGNodeRef owner = FXYGNodeGetOwner(child);
    if (owner != nullptr && owner != node) {
      FXYGNodeRemoveChild(owner, child);
    }
    t->scratch.push_back(child);
  }
  if (count > 0) {
    FXYGNodeSetMeasureFunc(node, nullptr);
  }
  FXYGNodeSetChildren(node, t->scratch.data(), t->scratch.size());
}

FLEX_API void flx_node_set_measured(Tree* t, int32_t id, int32_t measured, int32_t isText) {
  FXYGNodeRef node = t->slots[id]->node;
  FXYGNodeSetMeasureFunc(node, measured != 0 ? measureNode : nullptr);
  FXYGNodeSetNodeType(node, isText != 0 ? FXYGNodeTypeText : FXYGNodeTypeDefault);
}

FLEX_API void flx_set_styles(Tree* t, const int32_t* ids, const FlexStyle* styles, int32_t count) {
  for (int32_t i = 0; i < count; i++) {
    applyStyle(t->slots[ids[i]]->node, styles[i]);
  }
}

FLEX_API void flx_mark_dirty(Tree* t, const int32_t* ids, int32_t count) {
  for (int32_t i = 0; i < count; i++) {
    FXYGNodeRef node = t->slots[ids[i]]->node;
    if (FXYGNodeHasMeasureFunc(node)) {
      FXYGNodeMarkDirty(node);
    }
  }
}

FLEX_API int32_t flx_calculate(
    Tree* t,
    int32_t root,
    float width,
    float height,
    int32_t direction,
    FlexRect* out,
    int32_t capacity) {
  FXYGNodeRef node = t->slots[root]->node;
  FXYGNodeCalculateLayout(node, width, height, static_cast<FXYGDirection>(direction));
  int32_t count = 0;
  collect(node, 0, 0, out, capacity, count);
  return count;
}

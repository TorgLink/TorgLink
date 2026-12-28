import { t } from "../session.js";
import { nav } from "../router.js";
import { el, clear } from "../dom.js";
import { groupsStub } from "../groups-stub.js";

export function GroupsPage() {
  const listEl = el("div", { class: "stack" });

  function renderList() {
    clear(listEl);
    const rows = groupsStub.list();
    if (rows.length === 0) {
      listEl.appendChild(el("div", { class: "empty" }, t("groups.hub.empty")));
      return;
    }
    for (const g of rows) {
      listEl.appendChild(
        el(
          "div",
          {
            class: "item",
            onclick: () => nav(g.isPending ? `/app/groups/${g.groupId}/pending` : `/app/groups/${g.groupId}`)
          },
          el("div", { class: "meta" },
            el("div", { class: "title" }, g.name),
            el("div", { class: "sub" }, g.isPending ? t("groups.pending.waiting") : g.groupId)
          )
        )
      );
    }
  }

  renderList();

  return el(
    "div",
    { class: "screen stack" },
    el("h2", null, t("groups.hub.title")),
    el("p", { class: "muted" }, t("groups.delivery.aggregate_only") + " ✓✓"),
    el(
      "div",
      { class: "row" },
      el("button", { onclick: () => nav("/app/groups/create") }, t("groups.create.action")),
      el("button", { class: "ghost", onclick: () => nav("/app/groups/join") }, t("groups.join.action"))
    ),
    listEl
  );
}

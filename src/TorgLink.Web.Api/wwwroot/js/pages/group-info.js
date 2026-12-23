import { t } from "../session.js";
import { nav } from "../router.js";
import { el, clear } from "../dom.js";
import { groupsStub, BAN_REASONS } from "../groups-stub.js";

function roleKey(role) {
  if (role === "Owner") return "groups.role.owner";
  if (role === "Admin") return "groups.role.admin";
  return "groups.role.member";
}

export function GroupInfoPage(groupId) {
  const g = groupsStub.get(groupId);
  if (!g) {
    return el("div", { class: "screen stack" }, el("div", { class: "empty" }, t("groups.info.missing")),
      el("button", { onclick: () => nav("/app/groups") }, t("common.back")));
  }
  if (g.isPending) {
    nav(`/app/groups/${groupId}/pending`);
    return el("div");
  }

  const listEl = el("div", { class: "stack" });

  function reload() {
    clear(listEl);
    const members = groupsStub.members(groupId);
    for (const m of members) {
      const canDm = groupsStub.canDm(m, g.myStatus);
      const canMod =
        g.myStatus === "Active" &&
        (g.myRole === "Owner" || g.myRole === "Admin") &&
        m.role === "Member" &&
        !m.isBot;
      const actions = [];
      if (canDm) {
        actions.push(
          el(
            "button",
            {
              class: "ghost",
              onclick: () =>
                window.alert(t("groups.members.open_dm_hint", m.displayName, m.networkId))
            },
            t("groups.members.open_dm")
          )
        );
      }
      if (canMod) {
        actions.push(
          el(
            "button",
            {
              class: "ghost",
              onclick: () => {
                if (m.status === "Banned") {
                  try {
                    groupsStub.unban(groupId, m.networkId);
                    reload();
                  } catch (e) {
                    window.alert(e instanceof Error ? e.message : String(e));
                  }
                  return;
                }
                const reason = window.prompt(
                  t("groups.ban.reason_required") +
                    "\n" +
                    BAN_REASONS.map(([code, key]) => `${code}=${t(key)}`).join("\n"),
                  "1"
                );
                const code = Number(reason);
                if (!code || code < 1 || code > 15) {
                  window.alert(t("groups.ban.reason_required"));
                  return;
                }
                const comment = window.prompt(t("groups.ban.comment_ph"), "") || "";
                try {
                  groupsStub.ban(groupId, m.networkId, code, comment.slice(0, 30));
                  reload();
                } catch (e) {
                  window.alert(e instanceof Error ? e.message : String(e));
                }
              }
            },
            m.status === "Banned" ? t("groups.ban.unban") : t("groups.ban.action")
          )
        );
      }
      listEl.appendChild(
        el(
          "div",
          { class: "item" },
          el(
            "div",
            { class: "meta" },
            el(
              "div",
              { class: "title" },
              `${m.displayName} (${t(roleKey(m.role))})${m.isBot ? " · " + t("contact.bot_mark") : ""}`
            ),
            el(
              "div",
              { class: "sub" },
              `${m.networkId} · ${m.status === "Banned" ? t("groups.status.banned") : t("groups.status.active")}`
            )
          ),
          ...actions
        )
      );
    }
  }

  reload();

  const children = [
    el("h2", null, g.name),
    g.myStatus === "Banned" ? el("p", { class: "muted" }, t("groups.banned.can_dm_staff")) : null,
    el("p", { class: "muted" }, t("groups.delivery.aggregate_only")),
    g.myRole === "Owner" && g.myStatus === "Active"
      ? el("button", { onclick: () => nav(`/app/groups/${groupId}/policy`) }, t("groups.policy.open"))
      : null,
    listEl,
    el("button", { class: "ghost", onclick: () => nav("/app/groups") }, t("common.back"))
  ].filter(Boolean);

  return el("div", { class: "screen stack" }, ...children);
}

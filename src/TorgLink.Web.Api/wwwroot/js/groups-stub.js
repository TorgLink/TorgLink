// In-memory Groups v1 stub for UI scaffolding. TODO: bind to Actual State / CR / network.
const store = {
  localId: "web-local-nid",
  localName: "Me",
  groups: new Map()
};

function clonePolicy(p) {
  return {
    allowPhoto: p.allowPhoto,
    allowVideo: p.allowVideo,
    allowVoice: p.allowVoice,
    allowOtherBinary: p.allowOtherBinary,
    maxPhotoBytes: p.maxPhotoBytes,
    maxVideoBytes: p.maxVideoBytes,
    maxVoiceBytes: p.maxVoiceBytes,
    maxOtherBinaryBytes: p.maxOtherBinaryBytes
  };
}

function defaultPolicy() {
  return {
    allowPhoto: true,
    allowVideo: true,
    allowVoice: true,
    allowOtherBinary: true,
    maxPhotoBytes: 100 * 1024,
    maxVideoBytes: 1024 * 1024,
    maxVoiceBytes: 90 * 1024,
    maxOtherBinaryBytes: 5 * 1024 * 1024
  };
}

function summaryOf(g) {
  const me = g.members.find((m) => m.networkId === store.localId);
  return {
    groupId: g.groupId,
    name: g.name,
    description: g.description || "",
    ownerNetworkId: g.ownerNetworkId,
    myStatus: me?.status || "Left",
    myRole: me?.role || null,
    isPending: me?.status === "PendingJoin"
  };
}

export const groupsStub = {
  setLocalIdentity(networkId, displayName) {
    if (networkId) store.localId = String(networkId);
    if (displayName) store.localName = String(displayName);
  },

  list() {
    return [...store.groups.values()]
      .filter((g) => g.members.some((m) => m.networkId === store.localId && m.status !== "Left"))
      .map(summaryOf)
      .sort((a, b) => a.name.localeCompare(b.name));
  },

  create({ name, description }) {
    const n = (name || "").trim();
    if (!n) throw new Error("Group name is required.");
    const groupId = crypto.randomUUID();
    const g = {
      groupId,
      name: n,
      description: (description || "").trim(),
      ownerNetworkId: store.localId,
      policy: defaultPolicy(),
      members: [
        { networkId: store.localId, displayName: store.localName, role: "Owner", status: "Active", isBot: false },
        { networkId: "admin-demo-nid", displayName: "Demo Admin", role: "Admin", status: "Active", isBot: false },
        { networkId: "member-demo-nid", displayName: "Demo Member", role: "Member", status: "Active", isBot: false },
        { networkId: "bot-demo-nid", displayName: "Demo Bot", role: "Member", status: "Active", isBot: true }
      ]
    };
    store.groups.set(groupId, g);
    return summaryOf(g);
  },

  join(groupId) {
    let id = groupId;
    if (!id) id = crypto.randomUUID();
    let g = store.groups.get(id);
    if (!g) {
      g = {
        groupId: id,
        name: "Pending group",
        ownerNetworkId: "owner-demo-nid",
        policy: defaultPolicy(),
        members: [{ networkId: "owner-demo-nid", displayName: "Owner", role: "Owner", status: "Active", isBot: false }]
      };
      store.groups.set(id, g);
    }
    let me = g.members.find((m) => m.networkId === store.localId);
    if (!me) {
      g.members.push({
        networkId: store.localId,
        displayName: store.localName,
        role: "Member",
        status: "PendingJoin",
        isBot: false
      });
    } else if (me.status === "Left") {
      me.status = "PendingJoin";
      me.role = "Member";
    }
    return summaryOf(g);
  },

  get(groupId) {
    const g = store.groups.get(groupId);
    return g ? summaryOf(g) : null;
  },

  members(groupId) {
    const g = store.groups.get(groupId);
    if (!g) return [];
    const me = g.members.find((m) => m.networkId === store.localId);
    if (!me || me.status === "PendingJoin") return [];
    return g.members
      .filter((m) => m.status === "Active" || m.status === "Banned")
      .filter((m) => !(m.isBot && (m.role === "Owner" || m.role === "Admin")))
      .map((m) => ({ ...m }));
  },

  policy(groupId) {
    const g = store.groups.get(groupId);
    return clonePolicy(g ? g.policy : defaultPolicy());
  },

  setPolicy(groupId, policy) {
    const g = store.groups.get(groupId);
    if (!g) throw new Error("Group not found.");
    const me = g.members.find((m) => m.networkId === store.localId);
    if (!me || me.role !== "Owner" || me.status !== "Active") throw new Error("Only the active owner can set attachment policy.");
    g.policy = clonePolicy(policy);
  },

  ban(groupId, targetNetworkId, reason, comment) {
    if (!reason || reason < 1 || reason > 15) throw new Error("BanReasonCode 1–15 is required.");
    const g = store.groups.get(groupId);
    if (!g) throw new Error("Group not found.");
    const actor = g.members.find((m) => m.networkId === store.localId);
    if (!actor || actor.status !== "Active" || (actor.role !== "Owner" && actor.role !== "Admin"))
      throw new Error("Only active owner/admin can ban.");
    const target = g.members.find((m) => m.networkId === targetNetworkId);
    if (!target) throw new Error("Member not found.");
    if (target.role === "Owner") throw new Error("Cannot ban the owner.");
    if ((target.role === "Admin") && actor.role !== "Owner") throw new Error("Admin cannot ban another admin.");
    target.status = "Banned";
    target.banReason = reason;
    target.banComment = (comment || "").trim().slice(0, 30);
  },

  unban(groupId, targetNetworkId) {
    const g = store.groups.get(groupId);
    if (!g) throw new Error("Group not found.");
    const actor = g.members.find((m) => m.networkId === store.localId);
    if (!actor || actor.status !== "Active" || (actor.role !== "Owner" && actor.role !== "Admin"))
      throw new Error("Only active owner/admin can unban.");
    const target = g.members.find((m) => m.networkId === targetNetworkId);
    if (!target) throw new Error("Member not found.");
    target.status = "Active";
  },

  canDm(member, myStatus) {
    if (!member || member.isBot) return false;
    if ((member.role === "Owner" || member.role === "Admin") && member.status === "Active")
      return myStatus === "Active" || myStatus === "Banned";
    return false;
  }
};

export const BAN_REASONS = [
  [1, "groups.ban.reason.misconduct"],
  [2, "groups.ban.reason.insult"],
  [3, "groups.ban.reason.profanity"],
  [4, "groups.ban.reason.scam"],
  [5, "groups.ban.reason.pornography"],
  [6, "groups.ban.reason.violence"],
  [7, "groups.ban.reason.spam"],
  [8, "groups.ban.reason.ads"],
  [9, "groups.ban.reason.harassment"],
  [10, "groups.ban.reason.impersonation"],
  [11, "groups.ban.reason.privacy"],
  [12, "groups.ban.reason.illegal"],
  [13, "groups.ban.reason.compromised"],
  [14, "groups.ban.reason.mesh_abuse"],
  [15, "groups.ban.reason.other"]
];

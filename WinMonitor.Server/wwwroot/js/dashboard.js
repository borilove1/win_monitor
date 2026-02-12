const { createApp, ref, computed, onMounted, onUnmounted } = Vue;

// JWT 토큰 헬퍼
function getToken() { return localStorage.getItem('winmonitor_token'); }
function getUser() {
    try { return JSON.parse(localStorage.getItem('winmonitor_user') || '{}'); }
    catch { return {}; }
}
function authHeaders() {
    var h = { 'Content-Type': 'application/json' };
    var t = getToken();
    if (t) h['Authorization'] = 'Bearer ' + t;
    return h;
}

const app = createApp({
    setup() {
        const agents = ref([]);
        const connected = ref(false);
        const currentView = ref('home');
        const selectedBranch = ref(null);
        const selectedSubstation = ref(null);
        const selectedAgent = ref(null);
        const sidebarCollapsed = ref(false);
        const expandedBranches = ref([]);
        const expandedSubstations = ref([]);
        const eventLogs = ref([]);
        const currentUser = ref(getUser());

        let connection = null;

        // === SignalR 연결 ===
        onMounted(async () => {
            // 초기 데이터 로드
            try {
                const resp = await fetch('/api/agents', { headers: authHeaders() });
                const data = await resp.json();
                data.forEach(a => updateAgent(a));
            } catch (e) { console.error('Initial load failed:', e); }

            // 이벤트 로그 로드
            loadEventLogs();

            // SignalR 연결
            if (typeof signalR !== 'undefined') {
                connection = new signalR.HubConnectionBuilder()
                    .withUrl('/hubs/monitor')
                    .withAutomaticReconnect()
                    .build();

                connection.on('AgentUpdated', (agent) => {
                    updateAgent(agent);
                });

                connection.onreconnecting(() => { connected.value = false; });
                connection.onreconnected(() => { connected.value = true; });
                connection.onclose(() => { connected.value = false; });

                try {
                    await connection.start();
                    connected.value = true;
                } catch (e) {
                    console.error('SignalR connection failed:', e);
                }
            } else {
                // SignalR 미로드시 폴링
                setInterval(async () => {
                    try {
                        const resp = await fetch('/api/agents', { headers: authHeaders() });
                        const data = await resp.json();
                        agents.value = [];
                        data.forEach(a => updateAgent(a));
                    } catch (e) {}
                }, 5000);
                connected.value = true;
            }

            // 이벤트 로그 주기적 갱신
            setInterval(loadEventLogs, 30000);
        });

        async function loadEventLogs(agentId) {
            try {
                var url = agentId ? '/api/logs/' + agentId + '?count=30' : '/api/logs?count=30';
                var resp = await fetch(url, { headers: authHeaders() });
                if (resp.ok) {
                    eventLogs.value = await resp.json();
                }
            } catch (e) {}
        }

        function updateAgent(agentData) {
            const idx = agents.value.findIndex(a => a.agentId === agentData.agentId);
            if (idx >= 0) {
                agents.value[idx] = agentData;
            } else {
                agents.value.push(agentData);
            }
            // 현재 선택된 에이전트 업데이트
            if (selectedAgent.value && selectedAgent.value.agentId === agentData.agentId) {
                selectedAgent.value = agentData;
            }
        }

        // === Computed: Branch Tree ===
        const branchTree = computed(() => {
            const map = {};
            agents.value.forEach(agent => {
                const bId = agent.branchId || 'UNKNOWN';
                const bName = agent.branchName || '미분류';
                const sId = agent.substationId || 'UNKNOWN';
                const sName = agent.substationName || '미분류';

                if (!map[bId]) map[bId] = { id: bId, name: bName, substations: {} };
                if (!map[bId].substations[sId]) map[bId].substations[sId] = { id: sId, name: sName, agents: [] };
                map[bId].substations[sId].agents.push(agent);
            });

            return Object.values(map).map(b => ({
                ...b,
                substations: Object.values(b.substations)
            }));
        });

        const totalSubstations = computed(() => {
            return branchTree.value.reduce((sum, b) => sum + b.substations.length, 0);
        });

        const stats = computed(() => {
            let normal = 0, warning = 0, danger = 0, offline = 0;
            agents.value.forEach(a => {
                const s = a.status;
                if (s === 0) normal++;
                else if (s === 1) warning++;
                else if (s === 2) danger++;
                else offline++;
            });
            return { normal, warning, danger, offline };
        });

        // === Status helpers ===
        function getStatusName(status) {
            return ['normal', 'warning', 'danger', 'offline'][status] || 'offline';
        }
        function getStatusText(status) {
            return ['정상', '경고', '장애', '오프라인'][status] || '오프라인';
        }
        function getRecoveryStatusName(status) {
            return ['pending', 'inprogress', 'healthchecking', 'success', 'failed', 'skipped'][status] || 'pending';
        }
        function getRecoveryStatusText(status) {
            return ['대기', '실행중', '헬스체크중', '성공', '실패', '스킵'][status] || '대기';
        }

        function getBranchStatusClass(branch) {
            let worst = 0;
            branch.substations.forEach(sub => {
                sub.agents.forEach(a => {
                    if (a.status === 2) worst = Math.max(worst, 2);
                    else if (a.status === 1) worst = Math.max(worst, 1);
                    else if (a.status === 3 && worst < 1) worst = 3;
                });
            });
            return 'status-' + getStatusName(worst);
        }

        function getSubstationStatusClass(sub) {
            let worst = 0;
            sub.agents.forEach(a => {
                if (a.status === 2) worst = Math.max(worst, 2);
                else if (a.status === 1) worst = Math.max(worst, 1);
                else if (a.status === 3 && worst < 1) worst = 3;
            });
            return 'status-' + getStatusName(worst);
        }

        function getBranchAgentCount(branch) {
            return branch.substations.reduce((s, sub) => s + sub.agents.length, 0);
        }
        function getBranchDangerCount(branch) {
            let count = 0;
            branch.substations.forEach(sub => {
                sub.agents.forEach(a => { if (a.status === 2) count++; });
            });
            return count;
        }

        // === Navigation ===
        function goHome() {
            currentView.value = 'home'; selectedBranch.value = null;
            selectedSubstation.value = null; selectedAgent.value = null;
            loadEventLogs();
        }
        function selectBranch(branch) {
            currentView.value = 'branch'; selectedBranch.value = branch;
            selectedSubstation.value = null; selectedAgent.value = null;
            if (!expandedBranches.value.includes(branch.id)) expandedBranches.value.push(branch.id);
        }
        function selectSubstation(sub, branch) {
            currentView.value = 'substation'; selectedBranch.value = branch;
            selectedSubstation.value = sub; selectedAgent.value = null;
            if (!expandedBranches.value.includes(branch.id)) expandedBranches.value.push(branch.id);
            if (!expandedSubstations.value.includes(sub.id)) expandedSubstations.value.push(sub.id);
        }
        function selectAgent(agent, sub, branch) {
            currentView.value = 'server'; selectedBranch.value = branch;
            selectedSubstation.value = sub; selectedAgent.value = agent;
            loadEventLogs(agent.agentId);
        }
        function toggleBranch(id) {
            const i = expandedBranches.value.indexOf(id);
            i >= 0 ? expandedBranches.value.splice(i, 1) : expandedBranches.value.push(id);
        }
        function toggleSubstation(id) {
            const i = expandedSubstations.value.indexOf(id);
            i >= 0 ? expandedSubstations.value.splice(i, 1) : expandedSubstations.value.push(id);
        }

        // === Gauge helpers ===
        function getGauges(agent) {
            const r = agent.resources || {};
            const diskPct = r.disks?.length ? r.disks[0].percent : 0;
            return [
                { label: 'CPU', value: Math.round(r.cpuPercent || 0) },
                { label: 'MEM', value: Math.round(r.memoryPercent || 0) },
                { label: 'DISK', value: Math.round(diskPct) },
            ];
        }
        function getGaugesLarge(agent) {
            const r = agent.resources || {};
            const disk = r.disks?.length ? r.disks[0] : {};
            return [
                { label: 'CPU', value: Math.round(r.cpuPercent || 0) },
                { label: 'MEM', value: Math.round(r.memoryPercent || 0), detail: (r.memoryUsedGB || 0) + 'GB / ' + (r.memoryTotalGB || 0) + 'GB' },
                { label: 'DISK', value: Math.round(disk.percent || 0), detail: (disk.usedGB || 0) + 'GB / ' + (disk.totalGB || 0) + 'GB' },
            ];
        }
        function getGaugeClass(v) { return v >= 90 ? 'gauge-danger' : v >= 75 ? 'gauge-warning' : 'gauge-normal'; }
        function getGaugeDash(v) { var c = 2 * Math.PI * 50; return (v / 100 * c) + ' ' + c; }
        function getGaugeDashLarge(v) { var c = 2 * Math.PI * 65; return (v / 100 * c) + ' ' + c; }

        function formatTime(t) {
            if (!t) return '-';
            return new Date(t).toLocaleString('ko-KR');
        }

        // === Commands ===
        async function sendCommand(agentId, type, target) {
            var typeMap = { RestartService: 0, KillAndRestart: 1, RunBat: 2, Reboot: 3, StartRecoveryChain: 4 };
            if (type === 'Reboot' && !confirm('정말 PC를 재부팅하시겠습니까?')) return;

            if (!getToken()) {
                alert('로그인이 필요합니다.');
                window.location.href = '/login.html';
                return;
            }

            try {
                var resp = await fetch('/api/commands', {
                    method: 'POST',
                    headers: authHeaders(),
                    body: JSON.stringify({ agentId: agentId, type: typeMap[type] || 0, target: target || '' })
                });
                var data = await resp.json();
                if (!resp.ok) {
                    if (resp.status === 401) {
                        alert(data.message || '토큰이 만료되었습니다. 다시 로그인하세요.');
                        window.location.href = '/login.html';
                    } else {
                        alert('명령 전송 실패: ' + (data.message || resp.statusText));
                    }
                    return;
                }
                alert('명령이 전송되었습니다. (ID: ' + data.commandId + ')');
                loadEventLogs(agentId);
            } catch (e) {
                alert('명령 전송 실패: ' + e.message);
            }
        }

        // === Logout ===
        function logout() {
            localStorage.removeItem('winmonitor_token');
            localStorage.removeItem('winmonitor_user');
            window.location.href = '/login.html';
        }

        return {
            agents, connected, currentView, selectedBranch, selectedSubstation, selectedAgent,
            sidebarCollapsed, expandedBranches, expandedSubstations, eventLogs, currentUser,
            branchTree, totalSubstations, stats,
            goHome, selectBranch, selectSubstation, selectAgent, toggleBranch, toggleSubstation,
            getStatusName, getStatusText, getRecoveryStatusName, getRecoveryStatusText,
            getBranchStatusClass, getSubstationStatusClass, getBranchAgentCount, getBranchDangerCount,
            getGauges, getGaugesLarge, getGaugeClass, getGaugeDash, getGaugeDashLarge,
            formatTime, sendCommand, logout,
        };
    }
});

app.mount('#app');

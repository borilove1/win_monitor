import { RefreshCw, Layers, Settings } from 'lucide-react';

export function AutoRecovery() {
  return (
    <div className="space-y-3">
      {/* Auto Recovery Activation */}
      <section className="bg-gradient-to-br from-teal-50 to-cyan-50 rounded-lg p-3 border border-teal-100">
        <div className="flex items-center gap-1.5 mb-2">
          <input
            type="checkbox"
            id="enable-recovery"
            className="w-3.5 h-3.5 text-teal-600 bg-white border-slate-300 rounded focus:ring-teal-500"
          />
          <div className="flex items-center gap-1.5">
            <div className="p-1 bg-teal-100 rounded">
              <RefreshCw className="w-3 h-3 text-teal-600" />
            </div>
            <label htmlFor="enable-recovery" className="text-xs font-semibold text-slate-800 cursor-pointer">
              단계적 자동 복구 활성화
            </label>
          </div>
        </div>

        <p className="text-[10px] text-slate-600 ml-5 mb-1.5">
          복구 단계 (Order 순서로 실행)
        </p>

        {/* Order Table */}
        <div className="bg-white rounded-lg border border-teal-100 overflow-hidden ml-5">
          <div className="grid grid-cols-[50px_1fr_70px] gap-0 bg-teal-50 border-b border-teal-100 text-[10px]">
            <div className="px-1.5 py-1.5 font-medium text-slate-700 border-r border-teal-200">순서</div>
            <div className="px-1.5 py-1.5 font-medium text-slate-700 border-r border-teal-200">대상</div>
            <div className="px-1.5 py-1.5 font-medium text-slate-700">액션</div>
          </div>

          <div className="px-1.5 py-1.5 grid grid-cols-[50px_1fr_70px] gap-1.5 border-b border-slate-100">
            <input
              type="number"
              placeholder="1"
              className="px-1.5 py-0.5 text-[10px] bg-white border border-slate-200 rounded focus:outline-none focus:ring-1 focus:ring-teal-500"
            />
            <input
              type="text"
              placeholder="대상 선택"
              className="px-1.5 py-0.5 text-[10px] bg-white border border-slate-200 rounded focus:outline-none focus:ring-1 focus:ring-teal-500"
            />
            <select className="px-1.5 py-0.5 text-[10px] bg-white border border-slate-200 rounded focus:outline-none focus:ring-1 focus:ring-teal-500">
              <option>액션</option>
            </select>
          </div>

          <div className="px-1.5 py-6 text-center text-slate-400">
            <Layers className="w-6 h-6 mx-auto mb-1 opacity-30" />
            <p className="text-[10px]">복구 단계 미설정</p>
          </div>
        </div>
      </section>

      {/* Additional Settings */}
      <section className="bg-gradient-to-br from-indigo-50 to-blue-50 rounded-lg p-3 border border-indigo-100">
        <div className="flex items-center gap-1.5 mb-2">
          <div className="p-1 bg-indigo-100 rounded">
            <Settings className="w-3 h-3 text-indigo-600" />
          </div>
          <h2 className="text-xs font-semibold text-slate-800">복구 설정</h2>
        </div>

        <div className="grid grid-cols-2 gap-2">
          <div className="bg-white rounded-lg p-2 border border-indigo-100">
            <label className="block text-[10px] font-medium text-slate-700 mb-1">
              단계별 최대 재시도
            </label>
            <input
              type="number"
              defaultValue="1"
              className="w-full px-2 py-1 text-xs bg-slate-50 border border-slate-200 rounded focus:outline-none focus:ring-1 focus:ring-indigo-500"
            />
          </div>

          <div className="bg-white rounded-lg p-2 border border-indigo-100">
            <label className="block text-[10px] font-medium text-slate-700 mb-1">
              전체 실행 시
            </label>
            <select className="w-full px-2 py-1 text-xs bg-slate-50 border border-slate-200 rounded focus:outline-none focus:ring-1 focus:ring-indigo-500">
              <option>StopAndAlert</option>
              <option>ContinueAndAlert</option>
              <option>StopSilently</option>
            </select>
          </div>
        </div>
      </section>
    </div>
  );
}
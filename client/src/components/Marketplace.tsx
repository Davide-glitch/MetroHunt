import React from 'react';
import { KeyRound, ShoppingBag, Sparkles } from 'lucide-react';
import { getPropertyVisual } from '../utils/propertyVisuals';
import { PropertyImage } from './PropertyImage';
import { formatMoney, formatPercent } from '../lib/format';
import type { Property } from '../lib/types';

interface MarketplaceProps {
  listings: Property[];
  liquidBalance: number;
  onBuyProperty: (propertyId: number, rowVersion: string) => void;
  onGenerateListings: () => void;
  isBuying: boolean;
}

const DISTRICT_BADGE: Record<string, string> = {
  Financial: 'bg-amber-950/80 text-amber-300 border border-amber-500/30',
  Downtown: 'bg-blue-950/80 text-blue-300 border border-blue-500/30',
  Industrial: 'bg-orange-950/80 text-orange-300 border border-orange-500/30',
  Suburbs: 'bg-emerald-950/80 text-emerald-300 border border-emerald-500/30',
};

export const Marketplace: React.FC<MarketplaceProps> = ({
  listings,
  liquidBalance,
  onBuyProperty,
  onGenerateListings,
  isBuying,
}) => {
  return (
    <section className="bg-slate-900 border border-slate-800 rounded-3xl p-6 shadow-xl mb-6">
      <div className="flex flex-wrap justify-between items-center gap-4 mb-6">
        <div>
          <h3 className="text-base font-bold text-slate-100 flex items-center gap-2">
            <ShoppingBag size={18} className="text-blue-400" />
            Property Marketplace
          </h3>
          <p className="text-xs text-slate-400">
            {listings.length} {listings.length === 1 ? 'listing' : 'listings'} for sale. Compare price, rent and condition before you buy.
          </p>
        </div>

        <button
          type="button"
          onClick={onGenerateListings}
          className="flex items-center gap-1.5 px-3.5 py-2 rounded-xl text-xs font-semibold bg-slate-800 hover:bg-slate-700 text-slate-200 border border-slate-700 transition-all cursor-pointer shadow-sm"
        >
          <Sparkles size={14} className="text-amber-400" />
          More Listings
        </button>
      </div>

      {listings.length === 0 ? (
        <div className="text-center py-10 border border-dashed border-slate-800 rounded-xl text-sm text-slate-400">
          Nothing is for sale right now. Use “More Listings” to bring new properties to market.
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-5">
          {listings.map((prop) => {
            const canAfford = liquidBalance >= prop.price;
            const visual = getPropertyVisual(prop.type, prop.district, prop.id);
            const grossYield = prop.price > 0 ? (prop.monthlyRent * 12) / prop.price : 0;

            return (
              <article
                key={prop.id}
                className="group rounded-2xl flex flex-col justify-between transition-all duration-200 overflow-hidden border bg-slate-950 border-slate-800 hover:border-slate-700 hover:shadow-xl"
              >
                <div>
                  <div className="relative h-40 w-full overflow-hidden bg-slate-900">
                    <PropertyImage
                      type={prop.type}
                      district={prop.district}
                      id={prop.id}
                      alt={prop.title}
                      className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-500 filter brightness-90 group-hover:brightness-100"
                    />
                    <div className="absolute inset-0 bg-gradient-to-t from-slate-950 via-slate-950/20 to-transparent" />

                    <div className="absolute top-2.5 left-2.5 flex flex-wrap items-center gap-1.5 max-w-[80%]">
                      <span
                        className={`px-2 py-0.5 rounded text-[10px] font-mono font-bold uppercase tracking-wider backdrop-blur-md shadow-sm ${
                          DISTRICT_BADGE[prop.district] ?? DISTRICT_BADGE.Suburbs
                        }`}
                      >
                        {prop.district}
                      </span>
                      <span className="px-2 py-0.5 rounded text-[10px] font-mono font-medium bg-slate-950/80 text-slate-300 border border-slate-800 backdrop-blur-md">
                        {prop.type}
                      </span>
                    </div>

                    <div className="absolute top-2.5 right-2.5">
                      <span className="px-2 py-0.5 rounded text-[10px] font-mono bg-slate-950/85 text-slate-300 border border-slate-800 backdrop-blur-md">
                        {prop.condition}% condition
                      </span>
                    </div>

                    <div className="absolute bottom-2 left-2.5 right-2.5">
                      <span className="text-[10px] font-mono text-slate-300/90 truncate block drop-shadow-md">
                        {visual.badge} · {visual.architecturalStyle}
                      </span>
                    </div>
                  </div>

                  <div className="p-4 pt-3">
                    <h4 className="font-bold text-slate-100 text-sm mb-2 truncate" title={prop.title}>
                      {prop.title}
                    </h4>

                    <dl className="space-y-1.5 mb-3 text-xs font-mono">
                      <div className="flex justify-between text-slate-400">
                        <dt>Price</dt>
                        <dd className="text-slate-100 font-bold">{formatMoney(prop.price)}</dd>
                      </div>
                      <div className="flex justify-between text-slate-400">
                        <dt>Gross rent</dt>
                        <dd className="text-emerald-400 font-bold">+{formatMoney(prop.monthlyRent)}/mo</dd>
                      </div>
                      <div
                        className="flex justify-between text-slate-400"
                        title="Yearly rent divided by price, before vacancy, upkeep and financing."
                      >
                        <dt>Gross yield</dt>
                        <dd className="text-slate-200 font-bold">{formatPercent(grossYield)} / yr</dd>
                      </div>
                    </dl>
                  </div>
                </div>

                <div className="p-4 pt-0">
                  <button
                    type="button"
                    disabled={!canAfford || isBuying}
                    onClick={() => onBuyProperty(prop.id, prop.rowVersion)}
                    className={`w-full py-2.5 px-4 rounded-xl text-xs font-bold transition-all flex items-center justify-center gap-1.5 ${
                      canAfford
                        ? 'bg-emerald-500 hover:bg-emerald-400 text-slate-950 shadow-md shadow-emerald-500/20 cursor-pointer disabled:opacity-60 disabled:cursor-wait'
                        : 'bg-slate-900 text-slate-500 cursor-not-allowed border border-slate-800'
                    }`}
                  >
                    <KeyRound size={13} />
                    {canAfford ? 'Buy Property' : `Need ${formatMoney(prop.price - liquidBalance)} more`}
                  </button>
                </div>
              </article>
            );
          })}
        </div>
      )}
    </section>
  );
};

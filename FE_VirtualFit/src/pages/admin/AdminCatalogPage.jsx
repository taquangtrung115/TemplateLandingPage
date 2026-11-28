import { useCallback, useState } from 'react';
import { Plus } from 'lucide-react';
import { catalogApi } from '../../api/virtualFitApi';
import { ErrorNotice, FilterSelect, PageHeader, Pagination, RequestState, Table } from '../../components/Common';
import { SearchFilters, StateBadge, Tabs, useAdminList } from '../../components/admin/AdminControls';
import { CategoryEditor, ProductEditor, SkuEditor } from '../../components/admin/CatalogEditors';
import useAction from '../../hooks/useAction';
import useRequest from '../../hooks/useRequest';
import Modal from '../../components/Modal';
import { imageUrl, money } from '../../utils/format';

const activeLabels = { Active: 'Đang hiển thị', Inactive: 'Đã ẩn' };

export default function AdminCatalogPage() {
  const [tab, setTab] = useState('products');
  const [editor, setEditor] = useState(null);
  const categories = useRequest(useCallback(signal => catalogApi.categories(signal, true), []));
  const products = useAdminList(catalogApi.products, { includeInactive: true });
  const action = useAction();
  const close = () => { setEditor(null); action.setError(''); };
  const saved = () => { close(); categories.reload(); products.result.reload(); };
  const choices = Object.fromEntries((categories.data ?? []).map(row => [row.slug, row.name]));

  return <><PageHeader title="Danh mục và sản phẩm">
    <button className="button primary" onClick={() => setEditor({ type: tab, row: null })}><Plus size={18} /> {tab === 'categories' ? 'Thêm danh mục' : 'Thêm sản phẩm'}</button>
  </PageHeader>
    <Tabs label="Quản lý danh mục và sản phẩm" options={{ products: 'Sản phẩm & SKU', categories: 'Danh mục' }} value={tab} setValue={setTab} />
    {tab === 'categories' ? <section className="surface">
      <RequestState result={categories}><Table headers={['Danh mục', 'Slug', 'Thứ tự', 'Trạng thái', 'Thao tác']}>
        {(categories.data ?? []).map(row => <tr key={row.id}><td>{row.name}</td><td className="mono">{row.slug}</td><td>{row.sortOrder}</td>
          <td><StateBadge value={row.isActive ? 'Active' : 'Inactive'} labels={activeLabels} /></td>
          <td className="row-actions"><button className="button subtle" onClick={() => setEditor({ type: 'categories', row })}>Sửa</button>
            {row.isActive && <button className="button subtle" onClick={() => setEditor({ type: 'deleteCategory', row })}>Ẩn</button>}</td></tr>)}
      </Table></RequestState>
    </section> : <>
      <SearchFilters list={products} searchLabel="Tên hoặc SKU" extra={<FilterSelect label="Danh mục" value={products.filters.categorySlug}
        options={choices} onChange={value => products.filter('categorySlug', value)} />} />
      <section className="surface"><RequestState result={products.result}>
        <Table headers={['Sản phẩm', 'Mã', 'Giá bán', 'SKU', 'Trạng thái', 'Thao tác']}>
          {(products.result.data?.items ?? []).map(row => <tr key={row.id}>
            <td><div className="table-product"><img src={imageUrl(row.thumbnailUrl)} alt="" />{row.name}</div></td><td className="mono">{row.code}</td>
            <td className="mono">{money(row.basePrice)}</td><td>{row.variantSkus.length}</td>
            <td><StateBadge value={row.isActive ? 'Active' : 'Inactive'} labels={activeLabels} /></td>
            <td className="row-actions"><button className="button subtle" onClick={() => setEditor({ type: 'products', row })}>Sửa</button>
              <button className="button subtle" onClick={() => setEditor({ type: 'skus', row })}>SKU</button>
              {row.isActive && <button className="button subtle" onClick={() => setEditor({ type: 'deleteProduct', row })}>Ẩn</button>}</td></tr>)}
        </Table><Pagination result={products.result.data} onChange={products.setPage} />
      </RequestState></section>
    </>}
    {editor?.type === 'categories' && <CategoryEditor row={editor.row} {...{ close, saved }} />}
    {editor?.type === 'products' && <ProductEditor row={editor.row} categories={categories.data ?? []} {...{ close, saved }} />}
    {editor?.type === 'skus' && <SkuEditor product={editor.row} {...{ close, saved }} />}
    {editor?.type.startsWith('delete') && <Modal title={'Ẩn ' + editor.row.name} onClose={close} locked={action.busy}>
      <p>Sản phẩm hoặc danh mục sẽ được ẩn khỏi cửa hàng. Bạn có thể bật lại trong phần chỉnh sửa.</p>
      <ErrorNotice message={action.error} />
      <button className="button danger" disabled={action.busy} onClick={() => action.run(async () => {
        await (editor.type === 'deleteCategory' ? catalogApi.removeCategory : catalogApi.removeProduct)(editor.row.id);
        saved();
      })}>Xác nhận ẩn</button>
    </Modal>}
  </>;
}
